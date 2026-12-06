# Validation du schéma contre une base PostgreSQL réelle

Les tests unitaires du projet n'utilisent pas de base de données ([ADR 0008](../adr/0008-logique-d-affaires-testable.md)) : ils vérifient la logique d'affaires et le modèle d'EF Core, mais ni les contraintes réelles de PostgreSQL ni les requêtes que les dépôts exécutent. Les scripts de ce dossier comblent cet écart : appliqués à une base de développement une fois les migrations passées, ils exécutent les contraintes et les requêtes contre un PostgreSQL réel et comparent le résultat à ce que le schéma publié annonce. Ils documentent la validation demandée par l'issue #88 (valider le schéma contre une base de données réelle).

## Les scripts

| Script | Ce qu'il vérifie | Cas |
|---|---|---|
| [`01-catalogue.sql`](01-catalogue.sql) | Tables `jeu`, `mode_jeu`, `mecanique` et `jeu_mecanique` : contraintes `CHECK`, unicité, clés étrangères, `RESTRICT`, `CASCADE` et `SET NULL`, valeurs par défaut | 45 |
| [`02-possession.sql`](02-possession.sql) | Table `possession` : note de 1 à 10, parties jouées, unicité du couple (utilisateur, jeu), clés étrangères et suppressions | 14 |
| [`03-collection-lecture.sql`](03-collection-lecture.sql) | Lecture de la collection : total par utilisateur, tri stable (noms identiques départagés par l'identifiant), pagination, isolement entre utilisateurs | 10 |
| [`04-recherche.sql`](04-recherche.sql) | Recherche sans accents ni casse (extension `unaccent`), visibilité des jeux (validés, ou en attente du créateur seulement), indicateur de possession, jokers saisis traités comme des caractères | 15 |
| [`05-possession-ecritures.sql`](05-possession-ecritures.sql) | Modification et retrait d'une possession : le filtre par identifiant et utilisateur ne touche rien chez un autre utilisateur ; limites de la note, des parties jouées et du commentaire | 19 |
| [`06-ajout-jeu.sql`](06-ajout-jeu.sql) | Ajout d'un jeu à la collection : visibilité du jeu, et noms des violations d'unicité et de clé étrangère que le dépôt traduit en résultat | 12 |
| [`07-creation-jeu.sql`](07-creation-jeu.sql) | Création d'un jeu : chaque règle du domaine correspond à la contrainte `CHECK` attendue, noms des clés étrangères traduites, atomicité de la création du jeu, de ses mécaniques et de la possession | 30 |
| [`08-comptes-techniques.sql`](08-comptes-techniques.sql) | Comptes techniques « Système » et « Utilisateur supprimé » : contenu des données initiales, codes d'amitié réservés, format du code d'amitié, rôles, rattachement du contenu partagé à la suppression d'un compte | 16 |
| [`09-liaison-fournisseurs.sql`](09-liaison-fournisseurs.sql) | Liaison des fournisseurs (table `identite_externe`) : unicité de l'identité entre comptes (ADR 0004, règle 2), plusieurs connexions du même fournisseur, courriel facultatif et ses contraintes, clé étrangère, tri et isolement de la liste des connexions, suppression en cascade | 14 |
| [`10-suppression-compte.sql`](10-suppression-compte.sql) | Suppression de compte (ADR 0006) : raisons de l'ordre des étapes (`RESTRICT` sur les jeux, les annexes et les possessions), séquence complète dans une transaction, conservation du contenu partagé par rattachement au compte technique, suppression des possessions, des jeux non validés sans autre possession, des couvertures, de la photo et des connexions | 14 |
| [`11-filtre-collection.sql`](11-filtre-collection.sql) | Filtre de la collection (issue #13) : nombre de joueurs, meilleur nombre, durée maximale, note minimale, parties jouées, mode de jeu et mécaniques au choix, valeurs inconnues exclues, critères combinés, isolement entre personnes, noms des mécaniques triés | 16 |
| [`12-colonne-nom-recherche.sql`](12-colonne-nom-recherche.sql) | Colonne `jeu.nom_recherche` (ADR 0015) : fonction `unaccent_immuable` immuable, colonne générée stockée, index de trigrammes, extensions, valeurs sans accents ni casse, recalcul au changement de nom, écriture directe refusée, recherche « contient » et similarité de trigrammes | 15 |
| [`13-recherche-trigrammes.sql`](13-recherche-trigrammes.sql) | Recherche de jeux et détection des doublons (ADR 0015) : « contient » sans accents ni casse, tolérance aux fautes de frappe, texte trop court limité à « contient », jokers traités comme des caractères, similarité du nom entier pour les doublons avec un seuil plus strict que la recherche, nom court comparé à l'identique | 14 |
| [`14-amities.sql`](14-amities.sql) | Tables `demande_amitie` et `amitie` : une seule saisie (courriel ou code), code toujours rattaché à un compte, demande à soi-même refusée, statuts permis, une seule demande par personne visée, courriel sans égard à la casse, rattachement d'une demande par courriel à un compte avec saisie conservée, paire d'amis ordonnée et unique, clés étrangères et suppression en cascade d'un compte | 43 |
| [`15-courriel-verifie.sql`](15-courriel-verifie.sql) | Unicité du seul courriel vérifié ([ADR 0004](../adr/0004-liaison-comptes-fournisseurs.md), règle 1) : index partiel, copies non vérifiées acceptées, un seul compte par courriel vérifié sans égard à la casse, adresse libérée au changement, recherche d'un courriel à la création d'un compte | 14 |
| [`16-demande-verification.sql`](16-demande-verification.sql) | Table `demande_verification` ([ADR 0017](../adr/0017-verification-du-courriel.md)) : valeurs par défaut, échéance, demandes répétées acceptées, courriel sans égard à la casse, contraintes `CHECK`, clé étrangère, index et suppression en cascade | 18 |
| [`17-amities-depot.sql`](17-amities-depot.sql) | Requêtes du dépôt des amitiés : ordre des identifiants, recherche par courriel vérifié, demandes reçues et envoyées, changement d'état et annulation limités à la bonne personne, acceptation, liste et retrait des amis | 12 |
| [`18-collection-ami.sql`](18-collection-ami.sql) | Collection d'un ami : accès réservé aux amis d'une personne qui partage sa collection, liste limitée aux jeux validés, accès retiré dès que la visibilité ou l'amitié change | 10 |
| [`19-verification-depot.sql`](19-verification-depot.sql) | Requêtes du dépôt des demandes de vérification : demandes récentes par compte et par adresse, date d'envoi, suppression des seules demandes anciennes et échues | 8 |
| [`20-confirmation-courriel.sql`](20-confirmation-courriel.sql) | Confirmation d'un courriel : retrait du courriel des autres comptes, demandes d'amitié trouvées sans égard à la casse, contraintes qui justifient leur suppression, rattachement avec saisie conservée | 8 |
| [`21-photo-profil.sql`](21-photo-profil.sql) | Photo de profil ([ADR 0019](../adr/0019-photo-de-profil.md)) : contraintes de la table `annexe`, ordre des écritures du remplacement et du retrait, lecture limitée aux annexes qui sont une photo, liens entre deux personnes, suppression refusée d'un compte qui a encore une annexe | 14 |
| [`22-photo-amities.sql`](22-photo-amities.sql) | Requêtes du dépôt des amitiés qui lisent la photo : amis, demandes reçues, demandes envoyées avec jointure externe vers le compte visé | 4 |
| [`23-nom-affichage.sql`](23-nom-affichage.sql) | Modification du nom d'affichage : seul `NOT NULL` est imposé par la base (la longueur et le nom vide sont refusés par le code), comptes techniques de rôle `systeme`, accents et emoji, nom relu par les listes d'amis sans copie | 8 |
| [`24-retrait-connexion.sql`](24-retrait-connexion.sql) | Retrait d'une connexion externe ([ADR 0004](../adr/0004-liaison-comptes-fournisseurs.md)) : seule la connexion du compte visé est supprimée, le compte et sa photo restent, la connexion peut être liée de nouveau, la suppression du compte retire encore ses connexions; deux retraits simultanés à essayer à la main | 7 |
| [`25-demandes-annulees.sql`](25-demandes-annulees.sql) | Demandes d'amitié annulées : statut permis, index uniques partiels (une nouvelle demande est possible après une annulation, deux demandes actives restent refusées), effacement des seules demandes annulées anciennes et suppression en cascade | 10 |

## Exécution

1. Appliquer les migrations avec le compte de déploiement : en démarrant l'application avec la chaîne `ConnectionStrings:MeepleZoneMigration` dans les secrets de l'utilisateur, ou en exécutant `docs/schema/schema-idempotent.sql` (deux fois : la seconde ne doit rien changer). Les migrations ne s'appliquent jamais avec un compte d'administration du serveur : les tables en deviendraient propriétaires et le compte de l'application n'y aurait pas accès ([ADR 0007](../adr/0007-strategie-de-migrations.md)).
2. Exécuter chaque script **en entier**, avec le même compte. Les scripts qui l'indiquent commencent par afficher le compte utilisé.
3. La dernière requête de chaque script doit afficher `ok = true` à toutes les lignes.

Chaque script fonctionne dans une transaction qui se termine par un `ROLLBACK` : rien ne reste dans la base. Une fonction temporaire (`essayer`) exécute chaque cas et note soit `ok`, soit le nom de la contrainte violée (ou le code d'erreur) ; le résultat attendu est le nom de la contrainte que le schéma publié annonce, jamais une valeur copiée du code testé.

## Dernière exécution

Les 390 cas ont été exécutés du 11 novembre au 5 décembre 2026 contre la base de développement, chacun après l'application des migrations qu'il vérifie. Tous sont conformes. Une première exécution a échoué sur un problème de droits : les tables du catalogue et de `possession` avaient été créées avec un compte d'administration, ce qui les rendait inaccessibles au compte de l'application. Le script a révélé l'erreur, qui a été corrigée (propriétaire et privilèges) avant que le site ne s'en serve.

La migration des amitiés, vérifiée par `14-amities.sql` le 27 novembre, a été appliquée par l'application à son démarrage. Ce script a été exécuté de nouveau le 27 novembre, après l'ajout de la colonne `demande_amitie.code_destinataire`.

La migration qui limite l'unicité aux courriels vérifiés a été appliquée par l'application à son démarrage, puis vérifiée le 28 novembre par `08-comptes-techniques.sql` et `15-courriel-verifie.sql`. La migration de la table `demande_verification` a été appliquée de la même façon, puis vérifiée le 28 novembre par `16-demande-verification.sql`. Les requêtes du dépôt des amitiés ont été vérifiées le 28 novembre par `17-amities-depot.sql`, et la consultation de la collection d'un ami par `18-collection-ami.sql`. Les requêtes des demandes de vérification ont été vérifiées par `19-verification-depot.sql`, et la confirmation d'un courriel par `20-confirmation-courriel.sql`.

La photo de profil a été vérifiée le 30 novembre par `21-photo-profil.sql`. La première exécution a montré qu'une suppression bloquée par `ON DELETE RESTRICT` donne le code `23001` avec PostgreSQL 18, et non `23503` : le dépôt des comptes, qui ne reconnaissait que le second, a été corrigé. La lecture de la photo dans les listes d'amitié a été vérifiée le même jour par `22-photo-amities.sql`.

La modification du nom d'affichage a été vérifiée le 2 décembre par `23-nom-affichage.sql` (8 cas), et le retrait d'une connexion externe par `24-retrait-connexion.sql` (7 cas, tous conformes). L'essai manuel à deux fenêtres de la partie C de ce dernier script a aussi été fait le 2 décembre : la seconde transaction sérialisable, qui avait lu les deux connexions avant que la première retire l'une d'elles, a été refusée (« could not serialize access due to read/write dependencies among transactions », erreur `40001`), et le compte a gardé une connexion.

Les demandes d'amitié annulées ont été vérifiées le 5 décembre par `25-demandes-annulees.sql` (10 cas, tous conformes), après l'application de la migration `AjoutStatutDemandeAnnulee`.

## Ce que ces scripts ne prouvent pas

- **Le SQL réellement produit par EF Core.** Les scripts reproduisent en SQL la logique des requêtes ; ils ne passent pas par le fournisseur Npgsql. La traduction de `Contains` combiné à `Unaccent`, par exemple, n'est confirmée que par l'usage.
- **La mise à jour de `modifie_le`.** Elle est faite par un intercepteur de l'application, non par la base.
- **L'ordre alphabétique des noms**, qui dépend de la collation du serveur : les scripts regroupent les résultats par identifiant lorsque l'ordre n'est pas ce qui est vérifié.

Ces points relèvent d'un test d'intégration contre un PostgreSQL réel, prévu avec l'exécution des migrations en intégration continue.
