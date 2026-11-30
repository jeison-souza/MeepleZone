-- Validation de la photo de profil sur la base de développement : ordre des écritures du remplacement et du retrait,
-- contraintes de la table annexe, lecture limitée aux photos et liens qui donnent le droit de voir une photo.
-- Ne laisse rien dans la base : tout est annulé par le ROLLBACK final.
-- Prérequis : schema-idempotent.sql appliqué (deux fois : la seconde ne doit rien changer).
-- Exécuter en entier (Run all). Résultat attendu : toutes les lignes de la dernière requête avec ok = true.

-- A. Constats (lecture seule).
SELECT current_user AS compte;
SELECT migration_id FROM historique_migration ORDER BY migration_id DESC LIMIT 3;

-- B. Essais, dans une transaction annulée à la fin.
BEGIN;

CREATE TEMP TABLE resultat (test text, attendu text, obtenu text);

CREATE FUNCTION pg_temp.essayer(p_test text, p_sql text, p_attendu text) RETURNS void
LANGUAGE plpgsql AS $f$
DECLARE
    v_obtenu text;
BEGIN
    BEGIN
        EXECUTE p_sql;
        v_obtenu := 'ok';
    EXCEPTION WHEN OTHERS THEN
        GET STACKED DIAGNOSTICS v_obtenu = CONSTRAINT_NAME;
        v_obtenu := COALESCE(NULLIF(v_obtenu, ''), SQLSTATE);
    END;
    INSERT INTO resultat VALUES (p_test, p_attendu, v_obtenu);
END
$f$;

-- Moi (b1), une amie (b2), une personne qui me demande (b3), une personne que j'ai demandée (b4).
INSERT INTO utilisateur (id, nom_affichage, code_amitie)
VALUES ('00000000-0000-0000-0000-0000000000b1', 'Moi',      'ABCDEFGH'),
       ('00000000-0000-0000-0000-0000000000b2', 'Amie',     'JKLMNPQR'),
       ('00000000-0000-0000-0000-0000000000b3', 'Demande',  'STUVWXYZ'),
       ('00000000-0000-0000-0000-0000000000b4', 'Demandee', '23456789');

INSERT INTO amitie (utilisateur_a_id, utilisateur_b_id)
VALUES ('00000000-0000-0000-0000-0000000000b1', '00000000-0000-0000-0000-0000000000b2');

INSERT INTO demande_amitie (id, demandeur_id, destinataire_id, code_destinataire)
VALUES ('00000000-0000-0000-0000-0000000000d3', '00000000-0000-0000-0000-0000000000b3', '00000000-0000-0000-0000-0000000000b1', 'ABCDEFGH'),
       ('00000000-0000-0000-0000-0000000000d4', '00000000-0000-0000-0000-0000000000b1', '00000000-0000-0000-0000-0000000000b4', '23456789');

-- Contraintes de la table annexe.
SELECT pg_temp.essayer('nom de fichier vide refuse', $q$
    INSERT INTO annexe (id, nom_fichier, contenu, type_mime, taille_octets, cree_par_id)
    VALUES ('00000000-0000-0000-0000-0000000000f0', '', '\x01', 'image/webp', 1, '00000000-0000-0000-0000-0000000000b1') $q$,
    'ck_annexe_nom_fichier');
SELECT pg_temp.essayer('taille nulle refusee', $q$
    INSERT INTO annexe (id, nom_fichier, contenu, type_mime, taille_octets, cree_par_id)
    VALUES ('00000000-0000-0000-0000-0000000000f0', 'photo-profil.webp', '\x01', 'image/webp', 0, '00000000-0000-0000-0000-0000000000b1') $q$,
    'ck_annexe_taille_octets');
SELECT pg_temp.essayer('createur inexistant refuse', $q$
    INSERT INTO annexe (id, nom_fichier, contenu, type_mime, taille_octets, cree_par_id)
    VALUES ('00000000-0000-0000-0000-0000000000f0', 'photo-profil.webp', '\x01', 'image/webp', 1, '00000000-0000-0000-0000-0000000000ff') $q$,
    'fk_annexe_utilisateur_cree_par_id');

-- Premier envoi : annexe, puis référence.
SELECT pg_temp.essayer('premiere photo enregistree', $q$
    DO $x$ BEGIN
        INSERT INTO annexe (id, nom_fichier, contenu, type_mime, taille_octets, cree_par_id)
        VALUES ('00000000-0000-0000-0000-0000000000f1', 'photo-profil.webp', '\x0102', 'image/webp', 2, '00000000-0000-0000-0000-0000000000b1');
        UPDATE utilisateur SET photo_id = '00000000-0000-0000-0000-0000000000f1' WHERE id = '00000000-0000-0000-0000-0000000000b1';
    END $x$ $q$, 'ok');

-- Remplacement : nouvelle annexe, référence, puis suppression de l'ancienne.
SELECT pg_temp.essayer('remplacement sans annexe orpheline', $q$
    DO $x$ BEGIN
        INSERT INTO annexe (id, nom_fichier, contenu, type_mime, taille_octets, cree_par_id)
        VALUES ('00000000-0000-0000-0000-0000000000f2', 'photo-profil.webp', '\x030405', 'image/webp', 3, '00000000-0000-0000-0000-0000000000b1');
        UPDATE utilisateur SET photo_id = '00000000-0000-0000-0000-0000000000f2' WHERE id = '00000000-0000-0000-0000-0000000000b1';
        DELETE FROM annexe WHERE id = '00000000-0000-0000-0000-0000000000f1';
        IF (SELECT count(*) FROM annexe WHERE cree_par_id = '00000000-0000-0000-0000-0000000000b1') <> 1
           OR (SELECT photo_id FROM utilisateur WHERE id = '00000000-0000-0000-0000-0000000000b1')
              IS DISTINCT FROM '00000000-0000-0000-0000-0000000000f2' THEN
            RAISE EXCEPTION 'etat inattendu';
        END IF;
    END $x$ $q$, 'ok');

-- Lecture : seule une annexe qui est la photo d'un compte est retournée.
INSERT INTO annexe (id, nom_fichier, contenu, type_mime, taille_octets, cree_par_id)
VALUES ('00000000-0000-0000-0000-0000000000f9', 'couverture.webp', '\x09', 'image/webp', 1, '00000000-0000-0000-0000-0000000000b1');

SELECT pg_temp.essayer('la photo est lue', $q$
    DO $x$ BEGIN
        IF (SELECT count(*) FROM annexe a WHERE a.id = '00000000-0000-0000-0000-0000000000f2'
            AND EXISTS (SELECT 1 FROM utilisateur u WHERE u.photo_id = a.id)) <> 1 THEN
            RAISE EXCEPTION 'photo introuvable';
        END IF;
    END $x$ $q$, 'ok');
SELECT pg_temp.essayer('une autre annexe n est pas lue', $q$
    DO $x$ BEGIN
        IF EXISTS (SELECT 1 FROM annexe a WHERE a.id = '00000000-0000-0000-0000-0000000000f9'
                   AND EXISTS (SELECT 1 FROM utilisateur u WHERE u.photo_id = a.id)) THEN
            RAISE EXCEPTION 'annexe lue';
        END IF;
    END $x$ $q$, 'ok');
SELECT pg_temp.essayer('le proprietaire de la photo est retrouve', $q$
    DO $x$ BEGIN
        IF (SELECT id FROM utilisateur WHERE photo_id = '00000000-0000-0000-0000-0000000000f2')
           IS DISTINCT FROM '00000000-0000-0000-0000-0000000000b1' THEN
            RAISE EXCEPTION 'proprietaire inattendu';
        END IF;
    END $x$ $q$, 'ok');

-- Liens : amitié dans les deux ordres, demandes dans les deux sens.
SELECT pg_temp.essayer('amitie trouvee dans les deux ordres', $q$
    DO $x$ BEGIN
        IF NOT EXISTS (SELECT 1 FROM amitie WHERE
              (utilisateur_a_id = '00000000-0000-0000-0000-0000000000b2' AND utilisateur_b_id = '00000000-0000-0000-0000-0000000000b1')
           OR (utilisateur_a_id = '00000000-0000-0000-0000-0000000000b1' AND utilisateur_b_id = '00000000-0000-0000-0000-0000000000b2')) THEN
            RAISE EXCEPTION 'amitie introuvable';
        END IF;
    END $x$ $q$, 'ok');
SELECT pg_temp.essayer('demandes trouvees dans les deux sens, sans celles des autres', $q$
    DO $x$ BEGIN
        IF (SELECT count(*) FROM demande_amitie WHERE
              (demandeur_id = '00000000-0000-0000-0000-0000000000b1' AND destinataire_id = '00000000-0000-0000-0000-0000000000b3')
           OR (demandeur_id = '00000000-0000-0000-0000-0000000000b3' AND destinataire_id = '00000000-0000-0000-0000-0000000000b1')) <> 1
           OR (SELECT count(*) FROM demande_amitie WHERE
              (demandeur_id = '00000000-0000-0000-0000-0000000000b4' AND destinataire_id = '00000000-0000-0000-0000-0000000000b1')
           OR (demandeur_id = '00000000-0000-0000-0000-0000000000b1' AND destinataire_id = '00000000-0000-0000-0000-0000000000b4')) <> 1 THEN
            RAISE EXCEPTION 'demandes inattendues';
        END IF;
    END $x$ $q$, 'ok');

-- Suppression d'un compte qui a encore une annexe : refusée. PostgreSQL 18 donne alors « restrict_violation »
-- (23001), un des codes que le dépôt reconnaît.
SELECT pg_temp.essayer('compte avec annexe : suppression refusee', $q$
    DELETE FROM utilisateur WHERE id = '00000000-0000-0000-0000-0000000000b1' $q$, 'fk_annexe_utilisateur_cree_par_id');

DO $x$
BEGIN
    DELETE FROM utilisateur WHERE id = '00000000-0000-0000-0000-0000000000b1';
    INSERT INTO resultat VALUES ('compte avec annexe : code d erreur', '23001', 'ok');
EXCEPTION WHEN OTHERS THEN
    INSERT INTO resultat VALUES ('compte avec annexe : code d erreur', '23001', SQLSTATE);
END
$x$;

-- Retrait : référence vidée, puis annexe supprimée.
SELECT pg_temp.essayer('retrait de la photo', $q$
    DO $x$ BEGIN
        UPDATE utilisateur SET photo_id = NULL WHERE id = '00000000-0000-0000-0000-0000000000b1';
        DELETE FROM annexe WHERE id = '00000000-0000-0000-0000-0000000000f2';
        IF EXISTS (SELECT 1 FROM annexe WHERE id = '00000000-0000-0000-0000-0000000000f2') THEN
            RAISE EXCEPTION 'annexe restante';
        END IF;
    END $x$ $q$, 'ok');

-- Filet de sécurité : supprimer une annexe encore utilisée vide la référence.
SELECT pg_temp.essayer('annexe supprimee : reference videe', $q$
    DO $x$ BEGIN
        UPDATE utilisateur SET photo_id = '00000000-0000-0000-0000-0000000000f9' WHERE id = '00000000-0000-0000-0000-0000000000b1';
        DELETE FROM annexe WHERE id = '00000000-0000-0000-0000-0000000000f9';
        IF (SELECT photo_id FROM utilisateur WHERE id = '00000000-0000-0000-0000-0000000000b1') IS NOT NULL THEN
            RAISE EXCEPTION 'reference restante';
        END IF;
    END $x$ $q$, 'ok');

-- Résultat : ok doit valoir true partout.
SELECT test, attendu, obtenu, attendu = obtenu AS ok FROM resultat ORDER BY ok, test;

ROLLBACK;

-- C. Remplacements simultanés (à la main, dans deux fenêtres, avec le même compte de test) : ce que le dépôt attend
-- d'une transaction en lecture répétable. Remplacer <id> par l'identifiant d'un compte de développement.
--   Fenêtre 1 : BEGIN ISOLATION LEVEL REPEATABLE READ; SELECT photo_id FROM utilisateur WHERE id = '<id>';
--   Fenêtre 2 : BEGIN ISOLATION LEVEL REPEATABLE READ; SELECT photo_id FROM utilisateur WHERE id = '<id>';
--   Fenêtre 1 : UPDATE utilisateur SET modifie_le = now() WHERE id = '<id>'; COMMIT;
--   Fenêtre 2 : UPDATE utilisateur SET modifie_le = now() WHERE id = '<id>';   -- erreur 40001 attendue
--   Fenêtre 2 : ROLLBACK;
