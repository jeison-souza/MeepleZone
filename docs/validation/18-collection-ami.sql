-- Validation de la consultation de la collection d'un ami sur la base de développement.
-- Reproduit les requêtes du dépôt : accès (amitié et visibilité) et liste limitée aux jeux validés.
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

-- Nom de l'ami quand l'accès est permis, rien sinon.
CREATE FUNCTION pg_temp.nom_partageant(p_moi uuid, p_ami uuid) RETURNS text
LANGUAGE sql AS $f$
    SELECT u.nom_affichage FROM utilisateur u
    WHERE u.id = p_ami
      AND u.visibilite_collection = 'amis'
      AND EXISTS (SELECT 1 FROM amitie a
                  WHERE (a.utilisateur_a_id = p_moi AND a.utilisateur_b_id = p_ami)
                     OR (a.utilisateur_a_id = p_ami AND a.utilisateur_b_id = p_moi))
    LIMIT 1
$f$;

-- Moi (a2); un ami qui partage (a1), un ami à la collection privée (a3), une personne qui partage sans être amie (a4).
INSERT INTO utilisateur (id, nom_affichage, code_amitie, visibilite_collection)
VALUES ('00000000-0000-0000-0000-0000000000a1', 'Partage', 'ABCDEFGH', 'amis'),
       ('00000000-0000-0000-0000-0000000000a2', 'Moi',     'JKLMNPQR', 'privee'),
       ('00000000-0000-0000-0000-0000000000a3', 'Privee',  'STUVWXYZ', 'privee'),
       ('00000000-0000-0000-0000-0000000000a4', 'Inconnu', '23456789', 'amis');

INSERT INTO amitie (utilisateur_a_id, utilisateur_b_id)
VALUES ('00000000-0000-0000-0000-0000000000a1', '00000000-0000-0000-0000-0000000000a2'),
       ('00000000-0000-0000-0000-0000000000a2', '00000000-0000-0000-0000-0000000000a3');

INSERT INTO jeu (id, nom, cree_par_id, statut) VALUES
    ('00000000-0000-0000-0000-0000000000c1', 'Alpha essai', '00000000-0000-0000-0000-0000000000a1', 'valide'),
    ('00000000-0000-0000-0000-0000000000c2', 'Bravo essai', '00000000-0000-0000-0000-0000000000a1', 'en_attente'),
    ('00000000-0000-0000-0000-0000000000c3', 'Charlie essai', '00000000-0000-0000-0000-0000000000a4', 'valide');

INSERT INTO possession (id, utilisateur_id, jeu_id, note, commentaire, parties_jouees) VALUES
    ('00000000-0000-0000-0000-0000000000d1', '00000000-0000-0000-0000-0000000000a1', '00000000-0000-0000-0000-0000000000c1', 8, 'Très bon', 5),
    ('00000000-0000-0000-0000-0000000000d2', '00000000-0000-0000-0000-0000000000a1', '00000000-0000-0000-0000-0000000000c2', 9, NULL, 1),
    ('00000000-0000-0000-0000-0000000000d3', '00000000-0000-0000-0000-0000000000a4', '00000000-0000-0000-0000-0000000000c3', 7, NULL, 0);

SELECT pg_temp.verifier('ami qui partage : acces permis',
    $q$ pg_temp.nom_partageant('00000000-0000-0000-0000-0000000000a2', '00000000-0000-0000-0000-0000000000a1') = 'Partage' $q$);
SELECT pg_temp.verifier('ami a la collection privee : refuse',
    $q$ pg_temp.nom_partageant('00000000-0000-0000-0000-0000000000a2', '00000000-0000-0000-0000-0000000000a3') IS NULL $q$);
SELECT pg_temp.verifier('personne qui partage sans etre amie : refusee',
    $q$ pg_temp.nom_partageant('00000000-0000-0000-0000-0000000000a2', '00000000-0000-0000-0000-0000000000a4') IS NULL $q$);
SELECT pg_temp.verifier('sa propre identite : refusee',
    $q$ pg_temp.nom_partageant('00000000-0000-0000-0000-0000000000a2', '00000000-0000-0000-0000-0000000000a2') IS NULL $q$);
SELECT pg_temp.verifier('compte inexistant : refuse',
    $q$ pg_temp.nom_partageant('00000000-0000-0000-0000-0000000000a2', '00000000-0000-0000-0000-0000000000a9') IS NULL $q$);
UPDATE utilisateur SET visibilite_collection = 'amis' WHERE id = '00000000-0000-0000-0000-0000000000a2';
SELECT pg_temp.verifier('amitie trouvee quand l ami est le second de la paire',
    $q$ pg_temp.nom_partageant('00000000-0000-0000-0000-0000000000a1', '00000000-0000-0000-0000-0000000000a2') = 'Moi' $q$);

SELECT pg_temp.verifier('liste partagee : jeux valides du proprietaire seulement',
    $q$ (SELECT string_agg(j.nom, ',' ORDER BY j.nom, p.id) = 'Alpha essai'
         FROM possession p JOIN jeu j ON j.id = p.jeu_id
         WHERE p.utilisateur_id = '00000000-0000-0000-0000-0000000000a1' AND j.statut = 'valide') $q$);
SELECT pg_temp.verifier('liste partagee : note, commentaire et parties du proprietaire',
    $q$ (SELECT p.note = 8 AND p.commentaire = 'Très bon' AND p.parties_jouees = 5
         FROM possession p JOIN jeu j ON j.id = p.jeu_id
         WHERE p.utilisateur_id = '00000000-0000-0000-0000-0000000000a1' AND j.statut = 'valide') $q$);

-- La visibilité et l'amitié sont relues à chaque consultation.
UPDATE utilisateur SET visibilite_collection = 'privee' WHERE id = '00000000-0000-0000-0000-0000000000a1';
SELECT pg_temp.verifier('collection redevenue privee : refusee',
    $q$ pg_temp.nom_partageant('00000000-0000-0000-0000-0000000000a2', '00000000-0000-0000-0000-0000000000a1') IS NULL $q$);
UPDATE utilisateur SET visibilite_collection = 'amis' WHERE id = '00000000-0000-0000-0000-0000000000a1';
DELETE FROM amitie WHERE utilisateur_a_id = '00000000-0000-0000-0000-0000000000a1';
SELECT pg_temp.verifier('amitie retiree : refusee',
    $q$ pg_temp.nom_partageant('00000000-0000-0000-0000-0000000000a2', '00000000-0000-0000-0000-0000000000a1') IS NULL $q$);

-- Résultat : ok doit valoir true partout.
SELECT test, attendu, obtenu, attendu = obtenu AS ok FROM resultat ORDER BY ok, test;

ROLLBACK;
