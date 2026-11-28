-- Validation des requêtes du dépôt des demandes de vérification sur la base de développement.
-- Les contraintes de la table sont vérifiées par 16-demande-verification.sql; ce script reproduit la logique des requêtes.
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

INSERT INTO utilisateur (id, nom_affichage, code_amitie)
VALUES ('00000000-0000-0000-0000-0000000000b1', 'Essai 1', 'ABCDEFGH'),
       ('00000000-0000-0000-0000-0000000000b2', 'Essai 2', 'JKLMNPQR');

-- c1 et c2 : récentes; c3 : ancienne et échue; c4 : ancienne mais encore valide; c5 : récente d'un autre compte.
INSERT INTO demande_verification (id, utilisateur_id, courriel, cree_le, duree_validite)
VALUES ('00000000-0000-0000-0000-0000000000c1', '00000000-0000-0000-0000-0000000000b1', 'essai19@exemple.ca', now() - interval '2 hours', interval '24 hours'),
       ('00000000-0000-0000-0000-0000000000c2', '00000000-0000-0000-0000-0000000000b1', 'autre19@exemple.ca', now() - interval '5 minutes', interval '1 minute'),
       ('00000000-0000-0000-0000-0000000000c3', '00000000-0000-0000-0000-0000000000b1', 'essai19@exemple.ca', now() - interval '25 hours', interval '24 hours'),
       ('00000000-0000-0000-0000-0000000000c4', '00000000-0000-0000-0000-0000000000b1', 'essai19@exemple.ca', now() - interval '25 hours', interval '48 hours'),
       ('00000000-0000-0000-0000-0000000000c5', '00000000-0000-0000-0000-0000000000b2', 'Essai19@Exemple.CA', now() - interval '1 hour', interval '24 hours');

SELECT pg_temp.verifier('demandes recentes du compte seulement',
    $q$ (SELECT count(*) = 2 FROM demande_verification
         WHERE cree_le >= now() - interval '24 hours' AND utilisateur_id = '00000000-0000-0000-0000-0000000000b1') $q$);
SELECT pg_temp.verifier('derniere demande du compte',
    $q$ (SELECT max(cree_le) = now() - interval '5 minutes' FROM demande_verification
         WHERE cree_le >= now() - interval '24 hours' AND utilisateur_id = '00000000-0000-0000-0000-0000000000b1') $q$);
SELECT pg_temp.verifier('demandes vers une adresse, tous comptes confondus et sans egard a la casse',
    $q$ (SELECT count(*) = 2 FROM demande_verification
         WHERE cree_le >= now() - interval '24 hours' AND courriel = 'essai19@exemple.ca') $q$);
SELECT pg_temp.verifier('compte sans demande recente : aucune date',
    $q$ (SELECT max(cree_le) IS NULL FROM demande_verification
         WHERE cree_le >= now() - interval '24 hours' AND utilisateur_id = '00000000-0000-0000-0000-0000000000b9') $q$);

-- Date d'envoi : la seule ligne visée.
UPDATE demande_verification SET envoye_le = now() WHERE id = '00000000-0000-0000-0000-0000000000c1';
SELECT pg_temp.verifier('envoi date sur la seule demande visee',
    $q$ (SELECT count(*) = 1 AND bool_and(id = '00000000-0000-0000-0000-0000000000c1') FROM demande_verification
         WHERE envoye_le IS NOT NULL AND utilisateur_id = '00000000-0000-0000-0000-0000000000b1') $q$);

-- Suppression au passage : anciennes ET échues.
DELETE FROM demande_verification
WHERE cree_le < now() - interval '24 hours' AND cree_le + duree_validite < now()
  AND utilisateur_id IN ('00000000-0000-0000-0000-0000000000b1', '00000000-0000-0000-0000-0000000000b2');

SELECT pg_temp.verifier('demande ancienne et echue supprimee',
    $q$ NOT EXISTS (SELECT 1 FROM demande_verification WHERE id = '00000000-0000-0000-0000-0000000000c3') $q$);
SELECT pg_temp.verifier('demande ancienne encore valide conservee',
    $q$ EXISTS (SELECT 1 FROM demande_verification WHERE id = '00000000-0000-0000-0000-0000000000c4') $q$);
SELECT pg_temp.verifier('demande recente echue conservee pour les limites',
    $q$ EXISTS (SELECT 1 FROM demande_verification WHERE id = '00000000-0000-0000-0000-0000000000c2') $q$);

-- Résultat : ok doit valoir true partout.
SELECT test, attendu, obtenu, attendu = obtenu AS ok FROM resultat ORDER BY ok, test;

ROLLBACK;
