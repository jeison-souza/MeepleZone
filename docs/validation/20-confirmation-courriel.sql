-- Validation de la confirmation d'un courriel sur la base de développement : ordre des écritures de la transaction
-- et contraintes qui justifient la règle de rattachement des demandes d'amitié.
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

-- Moi (b1) et une autre personne (b2) ont le même courriel sans l'avoir vérifié; b3 demande, b4 est mon amie,
-- b5 m'a déjà demandée avec mon code.
INSERT INTO utilisateur (id, nom_affichage, code_amitie, courriel)
VALUES ('00000000-0000-0000-0000-0000000000b1', 'Moi',      'ABCDEFGH', 'essai20@exemple.ca'),
       ('00000000-0000-0000-0000-0000000000b2', 'Autre',    'JKLMNPQR', 'Essai20@Exemple.CA'),
       ('00000000-0000-0000-0000-0000000000b3', 'Demande',  'STUVWXYZ', NULL),
       ('00000000-0000-0000-0000-0000000000b4', 'Amie',     '23456789', NULL),
       ('00000000-0000-0000-0000-0000000000b5', 'Parcode',  '98765432', NULL);

INSERT INTO amitie (utilisateur_a_id, utilisateur_b_id)
VALUES ('00000000-0000-0000-0000-0000000000b1', '00000000-0000-0000-0000-0000000000b4');

INSERT INTO demande_amitie (id, demandeur_id, courriel_destinataire)
VALUES ('00000000-0000-0000-0000-0000000000d1', '00000000-0000-0000-0000-0000000000b1', 'essai20@exemple.ca'),
       ('00000000-0000-0000-0000-0000000000d3', '00000000-0000-0000-0000-0000000000b3', 'ESSAI20@exemple.ca'),
       ('00000000-0000-0000-0000-0000000000d5', '00000000-0000-0000-0000-0000000000b5', 'essai20@exemple.ca');
INSERT INTO demande_amitie (id, demandeur_id, destinataire_id, code_destinataire)
VALUES ('00000000-0000-0000-0000-0000000000e5', '00000000-0000-0000-0000-0000000000b5', '00000000-0000-0000-0000-0000000000b1', 'ABCDEFGH');

SELECT pg_temp.essayer('demandes non rattachees trouvees sans egard a la casse', $q$
    DO $x$ BEGIN
        IF (SELECT count(*) FROM demande_amitie WHERE courriel_destinataire = 'essai20@exemple.ca' AND destinataire_id IS NULL) <> 3 THEN
            RAISE EXCEPTION 'compte inattendu';
        END IF;
    END $x$ $q$, 'ok');

-- La règle supprime ces demandes : les rattacher violerait une contrainte.
SELECT pg_temp.essayer('rattacher sa propre demande est refuse', $q$
    UPDATE demande_amitie SET destinataire_id = '00000000-0000-0000-0000-0000000000b1'
    WHERE id = '00000000-0000-0000-0000-0000000000d1' $q$, 'ck_demande_amitie_demandeur_distinct');
SELECT pg_temp.essayer('rattacher une seconde demande de la meme personne est refuse', $q$
    UPDATE demande_amitie SET destinataire_id = '00000000-0000-0000-0000-0000000000b1'
    WHERE id = '00000000-0000-0000-0000-0000000000d5' $q$, 'ix_demande_amitie_demandeur_id_destinataire_id');

-- La transaction : date de vérification, retrait du courriel de l'autre compte, suppression et rattachement.
SELECT pg_temp.essayer('verification et retrait du courriel de l autre compte', $q$
    DO $x$ BEGIN
        UPDATE utilisateur SET courriel_verifie_le = now() WHERE id = '00000000-0000-0000-0000-0000000000b1';
        UPDATE utilisateur SET courriel = NULL
        WHERE id <> '00000000-0000-0000-0000-0000000000b1' AND courriel = 'essai20@exemple.ca' AND courriel_verifie_le IS NULL;
    END $x$ $q$, 'ok');
SELECT pg_temp.essayer('suppression des demandes inutiles puis rattachement des autres', $q$
    DO $x$ BEGIN
        DELETE FROM demande_amitie WHERE id IN ('00000000-0000-0000-0000-0000000000d1', '00000000-0000-0000-0000-0000000000d5');
        UPDATE demande_amitie SET destinataire_id = '00000000-0000-0000-0000-0000000000b1'
        WHERE id = '00000000-0000-0000-0000-0000000000d3';
    END $x$ $q$, 'ok');

SELECT pg_temp.essayer('l autre compte n a plus le courriel, le mien le garde', $q$
    DO $x$ BEGIN
        IF NOT EXISTS (SELECT 1 FROM utilisateur WHERE id = '00000000-0000-0000-0000-0000000000b2' AND courriel IS NULL)
           OR NOT EXISTS (SELECT 1 FROM utilisateur WHERE id = '00000000-0000-0000-0000-0000000000b1'
                          AND courriel = 'essai20@exemple.ca' AND courriel_verifie_le IS NOT NULL) THEN
            RAISE EXCEPTION 'courriels inattendus';
        END IF;
    END $x$ $q$, 'ok');
SELECT pg_temp.essayer('demande rattachee : saisie conservee', $q$
    DO $x$ BEGIN
        IF NOT EXISTS (SELECT 1 FROM demande_amitie WHERE id = '00000000-0000-0000-0000-0000000000d3'
                       AND destinataire_id = '00000000-0000-0000-0000-0000000000b1'
                       AND courriel_destinataire = 'essai20@exemple.ca' AND statut = 'en_attente') THEN
            RAISE EXCEPTION 'demande inattendue';
        END IF;
    END $x$ $q$, 'ok');
SELECT pg_temp.essayer('la demande deja rattachee reste', $q$
    DO $x$ BEGIN
        IF (SELECT count(*) FROM demande_amitie WHERE destinataire_id = '00000000-0000-0000-0000-0000000000b1') <> 2 THEN
            RAISE EXCEPTION 'compte inattendu';
        END IF;
    END $x$ $q$, 'ok');

-- Résultat : ok doit valoir true partout.
SELECT test, attendu, obtenu, attendu = obtenu AS ok FROM resultat ORDER BY ok, test;

ROLLBACK;
