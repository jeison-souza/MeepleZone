-- Validation des requêtes du dépôt des amitiés sur la base de développement.
-- Les contraintes des tables sont vérifiées par 14-amities.sql; ce script reproduit la logique des requêtes.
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

-- Moi (a2), un ami potentiel (a1, identifiant plus petit), une autre (f3, premier bit à 1) et une quatrième (a4).
INSERT INTO utilisateur (id, nom_affichage, code_amitie, courriel, courriel_verifie_le, visibilite_collection)
VALUES ('10000000-0000-0000-0000-0000000000a1', 'Zoé',     'ABCDEFGH', 'zoe@exemple.ca',  now(), 'amis'),
       ('20000000-0000-0000-0000-0000000000a2', 'Moi',     'JKLMNPQR', 'moi@exemple.ca',  NULL,  'privee'),
       ('f0000000-0000-0000-0000-0000000000f3', 'Alice',   'STUVWXYZ', 'alice@exemple.ca', NULL, 'privee'),
       ('30000000-0000-0000-0000-0000000000a4', 'Quatre',  '23456789', NULL,              NULL,  'privee');

SELECT pg_temp.verifier('ordre des identifiants identique a celui du code',
    $q$ '10000000-0000-0000-0000-0000000000a1'::uuid < 'f0000000-0000-0000-0000-0000000000f3'::uuid
        AND '7fffffff-0000-0000-0000-000000000000'::uuid < '80000000-0000-0000-0000-000000000000'::uuid $q$);

-- Recherche de la personne visée par courriel : seul un courriel vérifié l'établit.
SELECT pg_temp.verifier('courriel verifie retrouve sans egard a la casse',
    $q$ (SELECT count(*) = 1 FROM utilisateur WHERE courriel = 'ZOE@Exemple.CA' AND courriel_verifie_le IS NOT NULL) $q$);
SELECT pg_temp.verifier('courriel non verifie ignore',
    $q$ NOT EXISTS (SELECT 1 FROM utilisateur WHERE courriel = 'alice@exemple.ca' AND courriel_verifie_le IS NOT NULL) $q$);

-- Demandes : deux reçues en attente (dates distinctes), une ignorée reçue, et mes envois.
INSERT INTO demande_amitie (id, demandeur_id, destinataire_id, code_destinataire, statut, cree_le)
VALUES ('00000000-0000-0000-0000-0000000000d1', '10000000-0000-0000-0000-0000000000a1', '20000000-0000-0000-0000-0000000000a2', 'JKLMNPQR', 'en_attente', now() - interval '2 days'),
       ('00000000-0000-0000-0000-0000000000d2', 'f0000000-0000-0000-0000-0000000000f3', '20000000-0000-0000-0000-0000000000a2', 'JKLMNPQR', 'en_attente', now() - interval '1 day'),
       ('00000000-0000-0000-0000-0000000000d3', '30000000-0000-0000-0000-0000000000a4', '20000000-0000-0000-0000-0000000000a2', 'JKLMNPQR', 'ignoree', now()),
       ('00000000-0000-0000-0000-0000000000d4', '20000000-0000-0000-0000-0000000000a2', '10000000-0000-0000-0000-0000000000a1', 'ABCDEFGH', 'rejetee', now());
INSERT INTO demande_amitie (id, demandeur_id, courriel_destinataire)
VALUES ('00000000-0000-0000-0000-0000000000d5', '20000000-0000-0000-0000-0000000000a2', 'inconnu@exemple.ca');

SELECT pg_temp.verifier('boite de reception : en attente seulement, de la plus recente a la plus ancienne',
    $q$ (SELECT string_agg(u.nom_affichage, ',' ORDER BY d.cree_le DESC, d.id DESC) = 'Alice,Zoé'
         FROM demande_amitie d JOIN utilisateur u ON u.id = d.demandeur_id
         WHERE d.destinataire_id = '20000000-0000-0000-0000-0000000000a2' AND d.statut = 'en_attente') $q$);
SELECT pg_temp.verifier('demandes envoyees : tous les etats comptent',
    $q$ (SELECT count(*) = 2 FROM demande_amitie WHERE demandeur_id = '20000000-0000-0000-0000-0000000000a2') $q$);
SELECT pg_temp.verifier('doublon par courriel detecte sans egard a la casse',
    $q$ EXISTS (SELECT 1 FROM demande_amitie WHERE demandeur_id = '20000000-0000-0000-0000-0000000000a2' AND courriel_destinataire = 'Inconnu@Exemple.CA') $q$);

-- Changement d'état et annulation : limités à la bonne personne.
DO $x$ BEGIN
    UPDATE demande_amitie SET statut = 'rejetee'
    WHERE id = '00000000-0000-0000-0000-0000000000d3' AND destinataire_id = '20000000-0000-0000-0000-0000000000a2' AND statut = 'en_attente';
    DELETE FROM demande_amitie
    WHERE id = '00000000-0000-0000-0000-0000000000d1' AND demandeur_id = '20000000-0000-0000-0000-0000000000a2';
END $x$;
SELECT pg_temp.verifier('une demande ignoree ne change plus d etat',
    $q$ (SELECT statut = 'ignoree' FROM demande_amitie WHERE id = '00000000-0000-0000-0000-0000000000d3') $q$);
SELECT pg_temp.verifier('la personne ne peut annuler la demande d une autre',
    $q$ EXISTS (SELECT 1 FROM demande_amitie WHERE id = '00000000-0000-0000-0000-0000000000d1') $q$);

-- Acceptation de la demande de Zoé : la demande reçue et la demande inverse disparaissent, l'amitié naît.
DO $x$ BEGIN
    DELETE FROM demande_amitie
    WHERE id = '00000000-0000-0000-0000-0000000000d1' AND destinataire_id = '20000000-0000-0000-0000-0000000000a2' AND statut = 'en_attente';
    DELETE FROM demande_amitie
    WHERE (demandeur_id = '10000000-0000-0000-0000-0000000000a1' AND destinataire_id = '20000000-0000-0000-0000-0000000000a2')
       OR (demandeur_id = '20000000-0000-0000-0000-0000000000a2' AND destinataire_id = '10000000-0000-0000-0000-0000000000a1');
    INSERT INTO amitie (utilisateur_a_id, utilisateur_b_id)
    VALUES ('10000000-0000-0000-0000-0000000000a1', '20000000-0000-0000-0000-0000000000a2'),
           ('20000000-0000-0000-0000-0000000000a2', 'f0000000-0000-0000-0000-0000000000f3');
END $x$;
SELECT pg_temp.verifier('acceptation : aucune demande ne reste entre les deux personnes',
    $q$ NOT EXISTS (SELECT 1 FROM demande_amitie
                    WHERE (demandeur_id = '10000000-0000-0000-0000-0000000000a1' AND destinataire_id = '20000000-0000-0000-0000-0000000000a2')
                       OR (demandeur_id = '20000000-0000-0000-0000-0000000000a2' AND destinataire_id = '10000000-0000-0000-0000-0000000000a1')) $q$);
SELECT pg_temp.verifier('acceptation : les autres demandes restent',
    $q$ (SELECT count(*) = 3 FROM demande_amitie) $q$);

-- Liste des amis : des deux côtés de la paire, triée par nom.
SELECT pg_temp.verifier('amis des deux cotes de la paire, tries par nom, avec la visibilite',
    $q$ (SELECT string_agg(u.nom_affichage || ':' || u.visibilite_collection, ',' ORDER BY u.nom_affichage, u.id) = 'Alice:privee,Zoé:amis'
         FROM amitie a
         JOIN utilisateur u ON u.id = CASE WHEN a.utilisateur_a_id = '20000000-0000-0000-0000-0000000000a2' THEN a.utilisateur_b_id ELSE a.utilisateur_a_id END
         WHERE '20000000-0000-0000-0000-0000000000a2' IN (a.utilisateur_a_id, a.utilisateur_b_id)) $q$);

-- Retrait d'un ami : la seule paire visée.
DELETE FROM amitie
WHERE utilisateur_a_id = '10000000-0000-0000-0000-0000000000a1' AND utilisateur_b_id = '20000000-0000-0000-0000-0000000000a2';
SELECT pg_temp.verifier('retrait : seule la paire visee disparait',
    $q$ (SELECT count(*) = 1 FROM amitie WHERE '20000000-0000-0000-0000-0000000000a2' IN (utilisateur_a_id, utilisateur_b_id)) $q$);

-- Résultat : ok doit valoir true partout.
SELECT test, attendu, obtenu, attendu = obtenu AS ok FROM resultat ORDER BY ok, test;

ROLLBACK;
