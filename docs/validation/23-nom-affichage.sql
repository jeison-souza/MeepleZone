-- Validation de la modification du nom d'affichage sur la base de développement : ce que la base accepte à cet endroit
-- (aucune contrainte sur la longueur, seulement NOT NULL), les deux comptes techniques qui existent et le fait que les
-- listes d'amis relisent la colonne sans en garder de copie. La longueur (50 éléments de texte) et le nom vide sont
-- refusés par le code, pas par la base.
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

-- Moi (c1), une amie (c2).
INSERT INTO utilisateur (id, nom_affichage, code_amitie)
VALUES ('00000000-0000-0000-0000-0000000000c1', 'Moi',  'ABCDEFGH'),
       ('00000000-0000-0000-0000-0000000000c2', 'Amie', 'JKLMNPQR');

INSERT INTO amitie (utilisateur_a_id, utilisateur_b_id)
VALUES ('00000000-0000-0000-0000-0000000000c1', '00000000-0000-0000-0000-0000000000c2');

-- Les comptes techniques existent, avec le rôle que le code protège.
SELECT pg_temp.essayer('les deux comptes techniques ont le role systeme que le code protege', $q$
    DO $x$ BEGIN
        IF (SELECT count(*) FROM utilisateur WHERE role = 'systeme') < 2 THEN
            RAISE EXCEPTION 'comptes techniques absents';
        END IF;
    END $x$ $q$, 'ok');

-- Modification : seul le nom change, et modifie_le est mis à jour par l'application (ici, à la main, comme l'intercepteur).
SELECT pg_temp.essayer('nom modifie', $q$
    DO $x$ BEGIN
        UPDATE utilisateur SET nom_affichage = 'Marie Tremblay', modifie_le = now() WHERE id = '00000000-0000-0000-0000-0000000000c1';
        IF (SELECT nom_affichage FROM utilisateur WHERE id = '00000000-0000-0000-0000-0000000000c1') <> 'Marie Tremblay' THEN
            RAISE EXCEPTION 'nom inattendu';
        END IF;
    END $x$ $q$, 'ok');

-- La base n'impose que NOT NULL : ni la longueur ni le texte vide ne sont refusés ici.
DO $x$
BEGIN
    UPDATE utilisateur SET nom_affichage = NULL WHERE id = '00000000-0000-0000-0000-0000000000c1';
    INSERT INTO resultat VALUES ('nom nul refuse par la base', '23502', 'ok');
EXCEPTION WHEN OTHERS THEN
    INSERT INTO resultat VALUES ('nom nul refuse par la base', '23502', SQLSTATE);
END
$x$;
SELECT pg_temp.essayer('nom de 50 caracteres accepte', $q$
    UPDATE utilisateur SET nom_affichage = repeat('a', 50) WHERE id = '00000000-0000-0000-0000-0000000000c1' $q$, 'ok');
SELECT pg_temp.essayer('nom plus long accepte par la base (le code le refuse)', $q$
    UPDATE utilisateur SET nom_affichage = repeat('a', 200) WHERE id = '00000000-0000-0000-0000-0000000000c1' $q$, 'ok');
SELECT pg_temp.essayer('accents, caracteres combines et emoji acceptes', $q$
    UPDATE utilisateur SET nom_affichage = 'Jo' || chr(227) || 'o ' || chr(127922) WHERE id = '00000000-0000-0000-0000-0000000000c1' $q$, 'ok');

-- L'amitié relit le nom actuel : aucune copie dans demande_amitie ni amitie.
UPDATE utilisateur SET nom_affichage = 'Nouveau nom' WHERE id = '00000000-0000-0000-0000-0000000000c1';
SELECT pg_temp.essayer('la liste d amis voit le nouveau nom', $q$
    DO $x$ BEGIN
        IF (SELECT u.nom_affichage FROM amitie a
            JOIN utilisateur u ON u.id = CASE WHEN a.utilisateur_a_id = '00000000-0000-0000-0000-0000000000c2'
                                              THEN a.utilisateur_b_id ELSE a.utilisateur_a_id END
            WHERE '00000000-0000-0000-0000-0000000000c2' IN (a.utilisateur_a_id, a.utilisateur_b_id)) <> 'Nouveau nom' THEN
            RAISE EXCEPTION 'nom ancien';
        END IF;
    END $x$ $q$, 'ok');
SELECT pg_temp.essayer('aucune colonne de nom dans les tables d amitie', $q$
    DO $x$ BEGIN
        IF EXISTS (SELECT 1 FROM information_schema.columns
                   WHERE table_name IN ('amitie', 'demande_amitie', 'possession') AND column_name LIKE '%nom%') THEN
            RAISE EXCEPTION 'copie du nom';
        END IF;
    END $x$ $q$, 'ok');

-- Résultat : ok doit valoir true partout.
SELECT test, attendu, obtenu, attendu = obtenu AS ok FROM resultat ORDER BY ok, test;

ROLLBACK;
