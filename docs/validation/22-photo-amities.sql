-- Validation des requêtes du dépôt des amitiés qui lisent la photo : liste des amis, demandes reçues et demandes
-- envoyées (jointure externe vers le compte visé). La décision de montrer le nom et la photo relève du code (ADR 0019).
-- Ne laisse rien dans la base : tout est annulé par le ROLLBACK final.
-- Prérequis : schema-idempotent.sql appliqué (deux fois : la seconde ne doit rien changer).
-- Exécuter en entier (Run all). Résultat attendu : toutes les lignes de la dernière requête avec ok = true.

-- A. Constats (lecture seule).
SELECT current_user AS compte;
SELECT migration_id FROM historique_migration ORDER BY migration_id DESC LIMIT 3;

-- B. Essais, dans une transaction annulée à la fin.
BEGIN;

CREATE TEMP TABLE resultat (test text, attendu text, obtenu text);

CREATE FUNCTION pg_temp.verifier(p_test text, p_condition text) RETURNS void
LANGUAGE plpgsql AS $f$
DECLARE
    v_ok boolean;
BEGIN
    EXECUTE 'SELECT ' || p_condition INTO v_ok;
    INSERT INTO resultat VALUES (p_test, 'true', COALESCE(v_ok::text, 'null'));
END
$f$;

-- Moi (b1), une amie avec photo (a1, identifiant plus petit), une amie sans photo (c1), une personne qui me demande
-- (d1) et une personne que j'ai demandée avec son code (e1).
INSERT INTO utilisateur (id, nom_affichage, code_amitie)
VALUES ('00000000-0000-0000-0000-0000000000b1', 'Moi',      'ABCDEFGH'),
       ('00000000-0000-0000-0000-0000000000a1', 'Avec',     'JKLMNPQR'),
       ('00000000-0000-0000-0000-0000000000c1', 'Sans',     'STUVWXYZ'),
       ('00000000-0000-0000-0000-0000000000d1', 'Demande',  '23456789'),
       ('00000000-0000-0000-0000-0000000000e1', 'Demandee', '98765432');

INSERT INTO annexe (id, nom_fichier, contenu, type_mime, taille_octets, cree_par_id)
VALUES ('00000000-0000-0000-0000-0000000000fa', 'photo-profil.webp', '\x01', 'image/webp', 1, '00000000-0000-0000-0000-0000000000a1'),
       ('00000000-0000-0000-0000-0000000000fd', 'photo-profil.webp', '\x01', 'image/webp', 1, '00000000-0000-0000-0000-0000000000d1'),
       ('00000000-0000-0000-0000-0000000000fe', 'photo-profil.webp', '\x01', 'image/webp', 1, '00000000-0000-0000-0000-0000000000e1');
UPDATE utilisateur SET photo_id = '00000000-0000-0000-0000-0000000000fa' WHERE id = '00000000-0000-0000-0000-0000000000a1';
UPDATE utilisateur SET photo_id = '00000000-0000-0000-0000-0000000000fd' WHERE id = '00000000-0000-0000-0000-0000000000d1';
UPDATE utilisateur SET photo_id = '00000000-0000-0000-0000-0000000000fe' WHERE id = '00000000-0000-0000-0000-0000000000e1';

INSERT INTO amitie (utilisateur_a_id, utilisateur_b_id)
VALUES ('00000000-0000-0000-0000-0000000000a1', '00000000-0000-0000-0000-0000000000b1'),
       ('00000000-0000-0000-0000-0000000000b1', '00000000-0000-0000-0000-0000000000c1');

-- Reçue de d1; envoyées : par code à e1 (la plus récente) et par courriel sans compte (la plus ancienne).
INSERT INTO demande_amitie (id, demandeur_id, destinataire_id, code_destinataire, cree_le)
VALUES ('00000000-0000-0000-0000-0000000001d1', '00000000-0000-0000-0000-0000000000d1', '00000000-0000-0000-0000-0000000000b1', 'ABCDEFGH', now()),
       ('00000000-0000-0000-0000-0000000001e1', '00000000-0000-0000-0000-0000000000b1', '00000000-0000-0000-0000-0000000000e1', '98765432', now());
INSERT INTO demande_amitie (id, demandeur_id, courriel_destinataire, cree_le)
VALUES ('00000000-0000-0000-0000-0000000001f1', '00000000-0000-0000-0000-0000000000b1', 'inconnu22@exemple.ca', now() - interval '1 day');

SELECT pg_temp.verifier('amis : photo de l autre personne, dans les deux ordres, vide sans photo',
    $q$ (SELECT string_agg(u.nom_affichage || ':' || COALESCE(u.photo_id::text, '-'), ',' ORDER BY u.nom_affichage, u.id)
         = 'Avec:00000000-0000-0000-0000-0000000000fa,Sans:-'
         FROM amitie a JOIN utilisateur u ON u.id = CASE WHEN a.utilisateur_a_id = '00000000-0000-0000-0000-0000000000b1'
                                                    THEN a.utilisateur_b_id ELSE a.utilisateur_a_id END
         WHERE a.utilisateur_a_id = '00000000-0000-0000-0000-0000000000b1'
            OR a.utilisateur_b_id = '00000000-0000-0000-0000-0000000000b1') $q$);

SELECT pg_temp.verifier('demandes recues : nom et photo de la personne qui demande',
    $q$ (SELECT count(*) = 1 AND bool_and(u.nom_affichage = 'Demande' AND u.photo_id = '00000000-0000-0000-0000-0000000000fd')
         FROM demande_amitie d JOIN utilisateur u ON u.id = d.demandeur_id
         WHERE d.destinataire_id = '00000000-0000-0000-0000-0000000000b1' AND d.statut = 'en_attente') $q$);

SELECT pg_temp.verifier('demandes envoyees : la demande sans compte reste dans la liste',
    $q$ (SELECT count(*) = 2 FROM demande_amitie d LEFT JOIN utilisateur u ON u.id = d.destinataire_id
         WHERE d.demandeur_id = '00000000-0000-0000-0000-0000000000b1') $q$);

SELECT pg_temp.verifier('demandes envoyees : nom et photo du compte rattache, vides sans compte, plus recente d abord',
    $q$ (SELECT string_agg(COALESCE(u.nom_affichage, '-') || ':' || COALESCE(u.photo_id::text, '-'), ',' ORDER BY d.cree_le DESC, d.id DESC)
         = 'Demandee:00000000-0000-0000-0000-0000000000fe,-:-'
         FROM demande_amitie d LEFT JOIN utilisateur u ON u.id = d.destinataire_id
         WHERE d.demandeur_id = '00000000-0000-0000-0000-0000000000b1') $q$);

-- Résultat : ok doit valoir true partout.
SELECT test, attendu, obtenu, attendu = obtenu AS ok FROM resultat ORDER BY ok, test;

ROLLBACK;
