-- Validation des demandes d'amitié annulées sur la base de développement : le statut « annulee » est permis, une
-- demande annulée ne bloque pas une nouvelle demande à la même personne ou au même courriel, deux demandes actives
-- restent refusées, et l'effacement ne touche que les demandes annulées anciennes de la personne.
-- Ne laisse rien dans la base : tout est annulé par le ROLLBACK final.
-- Prérequis : migration AjoutStatutDemandeAnnulee appliquée (au démarrage de l'application, ou avec
-- schema-idempotent.sql).
-- Exécuter en entier (Run all) avec le compte de déploiement. Résultat attendu : toutes les lignes de la dernière
-- requête avec ok = true.

-- A. Constats (lecture seule). La migration figure dans l'historique et les deux index uniques sont partiels.
SELECT current_user AS compte;
SELECT migration_id FROM historique_migration WHERE migration_id LIKE '%_AjoutStatutDemandeAnnulee';
SELECT indexname, indexdef FROM pg_indexes WHERE tablename = 'demande_amitie' ORDER BY indexname;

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

INSERT INTO utilisateur (id, nom_affichage, code_amitie) VALUES
    ('00000000-0000-0000-0000-0000000000b1', 'Essai 1', 'ABCDEFGH'),
    ('00000000-0000-0000-0000-0000000000b2', 'Essai 2', 'JKLMNPQR'),
    ('00000000-0000-0000-0000-0000000000b3', 'Essai 3', 'STUVWXYZ');

-- Une demande par code vers Essai 2 et une demande par courriel, toutes deux annulées.
INSERT INTO demande_amitie (id, demandeur_id, destinataire_id, code_destinataire)
VALUES ('00000000-0000-0000-0000-0000000000d1', '00000000-0000-0000-0000-0000000000b1', '00000000-0000-0000-0000-0000000000b2', 'JKLMNPQR');
INSERT INTO demande_amitie (id, demandeur_id, courriel_destinataire)
VALUES ('00000000-0000-0000-0000-0000000000d2', '00000000-0000-0000-0000-0000000000b1', 'nom@exemple.ca');

SELECT pg_temp.essayer('statut annulee accepte', $q$
    UPDATE demande_amitie SET statut = 'annulee'
    WHERE id IN ('00000000-0000-0000-0000-0000000000d1', '00000000-0000-0000-0000-0000000000d2') $q$, 'ok');
SELECT pg_temp.essayer('statut inconnu toujours refuse', $q$
    UPDATE demande_amitie SET statut = 'retiree' WHERE id = '00000000-0000-0000-0000-0000000000d1' $q$,
    'ck_demande_amitie_statut');

-- Après une annulation, une nouvelle demande est une nouvelle ligne.
SELECT pg_temp.essayer('nouvelle demande a la meme personne apres annulation', $q$
    INSERT INTO demande_amitie (id, demandeur_id, destinataire_id, code_destinataire)
    VALUES ('00000000-0000-0000-0000-0000000000d3', '00000000-0000-0000-0000-0000000000b1', '00000000-0000-0000-0000-0000000000b2', 'JKLMNPQR') $q$, 'ok');
SELECT pg_temp.essayer('nouvelle demande au meme courriel apres annulation, casse differente', $q$
    INSERT INTO demande_amitie (id, demandeur_id, courriel_destinataire)
    VALUES ('00000000-0000-0000-0000-0000000000d4', '00000000-0000-0000-0000-0000000000b1', 'NOM@exemple.ca') $q$, 'ok');

-- Deux demandes non annulées restent refusées, quel que soit leur état.
SELECT pg_temp.essayer('seconde demande active a la meme personne refusee', $q$
    INSERT INTO demande_amitie (id, demandeur_id, destinataire_id, code_destinataire)
    VALUES (gen_random_uuid(), '00000000-0000-0000-0000-0000000000b1', '00000000-0000-0000-0000-0000000000b2', 'JKLMNPQR') $q$,
    'ix_demande_amitie_demandeur_id_destinataire_id');
SELECT pg_temp.essayer('seconde demande active au meme courriel refusee', $q$
    INSERT INTO demande_amitie (id, demandeur_id, courriel_destinataire)
    VALUES (gen_random_uuid(), '00000000-0000-0000-0000-0000000000b1', 'nom@exemple.ca') $q$,
    'ix_demande_amitie_demandeur_id_courriel_destinataire');
SELECT pg_temp.essayer('rejetee bloque aussi une seconde demande', $q$
    DO $x$ BEGIN
        UPDATE demande_amitie SET statut = 'rejetee' WHERE id = '00000000-0000-0000-0000-0000000000d4';
        INSERT INTO demande_amitie (id, demandeur_id, courriel_destinataire)
        VALUES (gen_random_uuid(), '00000000-0000-0000-0000-0000000000b1', 'nom@exemple.ca');
    END $x$ $q$, 'ix_demande_amitie_demandeur_id_courriel_destinataire');

-- Plusieurs demandes annulées à la même personne sont permises.
SELECT pg_temp.essayer('plusieurs demandes annulees a la meme personne', $q$
    UPDATE demande_amitie SET statut = 'annulee' WHERE id = '00000000-0000-0000-0000-0000000000d3' $q$, 'ok');

-- Effacement : seulement les demandes annulées de la personne envoyées avant la limite (requête du dépôt).
INSERT INTO demande_amitie (id, demandeur_id, courriel_destinataire, statut, cree_le) VALUES
    ('00000000-0000-0000-0000-0000000000d5', '00000000-0000-0000-0000-0000000000b1', 'vieux@exemple.ca', 'annulee', now() - interval '25 hours'),
    ('00000000-0000-0000-0000-0000000000d6', '00000000-0000-0000-0000-0000000000b1', 'actif@exemple.ca', 'en_attente', now() - interval '25 hours'),
    ('00000000-0000-0000-0000-0000000000d7', '00000000-0000-0000-0000-0000000000b3', 'vieux@exemple.ca', 'annulee', now() - interval '25 hours');
SELECT pg_temp.essayer('effacement des seules annulees anciennes de la personne', $q$
    DO $x$ DECLARE v_nb integer; BEGIN
        DELETE FROM demande_amitie
        WHERE demandeur_id = '00000000-0000-0000-0000-0000000000b1' AND statut = 'annulee' AND cree_le < now() - interval '24 hours';
        GET DIAGNOSTICS v_nb = ROW_COUNT;
        IF v_nb <> 1
           OR EXISTS (SELECT 1 FROM demande_amitie WHERE id = '00000000-0000-0000-0000-0000000000d5')
           OR (SELECT count(*) FROM demande_amitie WHERE id IN (
                   '00000000-0000-0000-0000-0000000000d1', '00000000-0000-0000-0000-0000000000d6',
                   '00000000-0000-0000-0000-0000000000d7')) <> 3 THEN
            RAISE EXCEPTION 'effacement inattendu';
        END IF;
    END $x$ $q$, 'ok');

-- La suppression du compte efface aussi les demandes annulées.
SELECT pg_temp.essayer('suppression du compte : demandes annulees effacees', $q$
    DO $x$ BEGIN
        DELETE FROM utilisateur WHERE id = '00000000-0000-0000-0000-0000000000b1';
        IF EXISTS (SELECT 1 FROM demande_amitie WHERE demandeur_id = '00000000-0000-0000-0000-0000000000b1') THEN
            RAISE EXCEPTION 'demandes restantes';
        END IF;
    END $x$ $q$, 'ok');

-- Résultat : ok doit valoir true partout.
SELECT test, attendu, obtenu, attendu = obtenu AS ok FROM resultat ORDER BY ok, test;

ROLLBACK;
