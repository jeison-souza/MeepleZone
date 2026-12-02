-- Validation du retrait d'une connexion externe sur la base de développement : la suppression n'atteint que la
-- connexion du compte visé, le compte et sa photo ne bougent pas, la même connexion peut être liée de nouveau (au même
-- compte ou à un autre) et la suppression du compte retire encore ses connexions. La règle « jamais la dernière » est
-- appliquée par le code; la partie C montre à la main ce que le dépôt attend de deux retraits simultanés.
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

-- Moi (e1) avec deux connexions, une autre personne (e2) avec une connexion, et une photo pour moi.
INSERT INTO utilisateur (id, nom_affichage, code_amitie)
VALUES ('00000000-0000-0000-0000-0000000000e1', 'Moi',   'ABCDEFGH'),
       ('00000000-0000-0000-0000-0000000000e2', 'Autre', 'JKLMNPQR');

INSERT INTO identite_externe (id, utilisateur_id, fournisseur, identifiant_compte_externe)
VALUES ('00000000-0000-0000-0000-0000000000a1', '00000000-0000-0000-0000-0000000000e1', 'Google',    'sub-google-moi'),
       ('00000000-0000-0000-0000-0000000000a2', '00000000-0000-0000-0000-0000000000e1', 'Microsoft', 'id-microsoft-moi'),
       ('00000000-0000-0000-0000-0000000000a3', '00000000-0000-0000-0000-0000000000e2', 'Google',    'sub-google-autre');

INSERT INTO annexe (id, nom_fichier, contenu, type_mime, taille_octets, cree_par_id)
VALUES ('00000000-0000-0000-0000-0000000000f1', 'photo-profil.webp', '\x0102', 'image/webp', 2, '00000000-0000-0000-0000-0000000000e1');
UPDATE utilisateur SET photo_id = '00000000-0000-0000-0000-0000000000f1' WHERE id = '00000000-0000-0000-0000-0000000000e1';

-- Une connexion d'un autre compte n'est pas retirée (le dépôt filtre sur le compte et sur l'identifiant).
SELECT pg_temp.essayer('connexion d un autre compte non retiree', $q$
    DO $x$ DECLARE v_nb integer; BEGIN
        DELETE FROM identite_externe
        WHERE id = '00000000-0000-0000-0000-0000000000a3' AND utilisateur_id = '00000000-0000-0000-0000-0000000000e1';
        GET DIAGNOSTICS v_nb = ROW_COUNT;
        IF v_nb <> 0 OR NOT EXISTS (SELECT 1 FROM identite_externe WHERE id = '00000000-0000-0000-0000-0000000000a3') THEN
            RAISE EXCEPTION 'connexion retiree';
        END IF;
    END $x$ $q$, 'ok');

-- Le retrait supprime seulement la connexion visée; le compte, sa photo et ses autres connexions restent.
SELECT pg_temp.essayer('retrait de la connexion Microsoft', $q$
    DO $x$ DECLARE v_nb integer; BEGIN
        DELETE FROM identite_externe
        WHERE id = '00000000-0000-0000-0000-0000000000a2' AND utilisateur_id = '00000000-0000-0000-0000-0000000000e1';
        GET DIAGNOSTICS v_nb = ROW_COUNT;
        IF v_nb <> 1
           OR (SELECT count(*) FROM identite_externe WHERE utilisateur_id = '00000000-0000-0000-0000-0000000000e1') <> 1
           OR NOT EXISTS (SELECT 1 FROM identite_externe WHERE id = '00000000-0000-0000-0000-0000000000a1')
           OR (SELECT photo_id FROM utilisateur WHERE id = '00000000-0000-0000-0000-0000000000e1')
              IS DISTINCT FROM '00000000-0000-0000-0000-0000000000f1' THEN
            RAISE EXCEPTION 'etat inattendu';
        END IF;
    END $x$ $q$, 'ok');

-- La connexion retirée ne retrouve plus le compte.
SELECT pg_temp.essayer('la connexion retiree ne retrouve plus le compte', $q$
    DO $x$ BEGIN
        IF EXISTS (SELECT 1 FROM identite_externe WHERE fournisseur = 'Microsoft' AND identifiant_compte_externe = 'id-microsoft-moi') THEN
            RAISE EXCEPTION 'connexion encore la';
        END IF;
    END $x$ $q$, 'ok');

-- Elle peut être liée de nouveau, au même compte puis (après un autre retrait) à un autre compte.
SELECT pg_temp.essayer('liee de nouveau au meme compte', $q$
    INSERT INTO identite_externe (id, utilisateur_id, fournisseur, identifiant_compte_externe)
    VALUES ('00000000-0000-0000-0000-0000000000a4', '00000000-0000-0000-0000-0000000000e1', 'Microsoft', 'id-microsoft-moi') $q$, 'ok');
SELECT pg_temp.essayer('deja liee ailleurs : refusee par l unicite', $q$
    INSERT INTO identite_externe (id, utilisateur_id, fournisseur, identifiant_compte_externe)
    VALUES ('00000000-0000-0000-0000-0000000000a5', '00000000-0000-0000-0000-0000000000e2', 'Microsoft', 'id-microsoft-moi') $q$,
    'ix_identite_externe_fournisseur_identifiant_compte_externe');
SELECT pg_temp.essayer('liee a un autre compte apres le retrait', $q$
    DO $x$ BEGIN
        DELETE FROM identite_externe WHERE id = '00000000-0000-0000-0000-0000000000a4' AND utilisateur_id = '00000000-0000-0000-0000-0000000000e1';
        INSERT INTO identite_externe (id, utilisateur_id, fournisseur, identifiant_compte_externe)
        VALUES ('00000000-0000-0000-0000-0000000000a5', '00000000-0000-0000-0000-0000000000e2', 'Microsoft', 'id-microsoft-moi');
    END $x$ $q$, 'ok');

-- La suppression du compte retire encore ses connexions (CASCADE), photo comprise : la photo se supprime par le code.
SELECT pg_temp.essayer('suppression du compte : connexions retirees', $q$
    DO $x$ BEGIN
        UPDATE utilisateur SET photo_id = NULL WHERE id = '00000000-0000-0000-0000-0000000000e2';
        DELETE FROM utilisateur WHERE id = '00000000-0000-0000-0000-0000000000e2';
        IF EXISTS (SELECT 1 FROM identite_externe WHERE utilisateur_id = '00000000-0000-0000-0000-0000000000e2') THEN
            RAISE EXCEPTION 'connexions restantes';
        END IF;
    END $x$ $q$, 'ok');

-- Résultat : ok doit valoir true partout.
SELECT test, attendu, obtenu, attendu = obtenu AS ok FROM resultat ORDER BY ok, test;

ROLLBACK;

-- C. Deux retraits simultanés (à la main, dans deux fenêtres) : ce que le dépôt attend d'une transaction sérialisable.
-- Préparer un compte de développement avec exactement deux connexions (<a> et <b>) et remplacer <id>, <a>, <b>.
--   Fenêtre 1 : BEGIN ISOLATION LEVEL SERIALIZABLE; SELECT id FROM identite_externe WHERE utilisateur_id = '<id>';
--   Fenêtre 2 : BEGIN ISOLATION LEVEL SERIALIZABLE; SELECT id FROM identite_externe WHERE utilisateur_id = '<id>';
--   Fenêtre 1 : DELETE FROM identite_externe WHERE id = '<a>' AND utilisateur_id = '<id>'; COMMIT;
--   Fenêtre 2 : DELETE FROM identite_externe WHERE id = '<b>' AND utilisateur_id = '<id>'; COMMIT;
--               -- erreur 40001 attendue : le compte garde donc une connexion. Puis ROLLBACK.
-- (Si la fenêtre 2 réussit, le compte n'a plus de connexion : le dépôt n'est pas sûr.)
