---
title: "Notes et To-Do List"
menus:
  main:
    name: "ToDo"
    weight: 99
date: 2026-10-06
draft: true
hidden: false
---

## 📌 Planification (périmètre révisé)

### Jalon 2 : Architecture et données (02/11)
- [x] Choisir la base de données : PostgreSQL (ADR 0005)
- [x] Schéma de données commenté, dans `docs/schema/` : version 0.6 publiée, avec toutes les tables du produit minimal viable (comptes, jeux, collection, amitiés)
- [x] Source de données des jeux : base locale alimentée par les utilisateurs; BoardGameGeek hors du produit minimal viable
- [x] Authentification déléguée (Google et Microsoft) : connexion en place (ADR 0001), enregistrement de l'utilisateur dans la base à la connexion et écran de choix quand un compte existe peut-être déjà
- [x] Rédiger 2 à 3 ADR dans `docs/adr/` (ADR 0001 à 0009 acceptés; l'ADR 0004 a été amendé le 14/10 et l'ADR 0007 le 15/10, pour le chiffrement de la connexion)
- [x] Stratégie de migrations et comptes de base de données : migrations EF Core générées, appliquées par script, deux comptes distincts pour le déploiement et pour l'application (ADR 0007)
- [x] Serveur PostgreSQL préparé : connexion chiffrée (TLS) vérifiée, comptes séparés, bases de développement et de production
- [x] Organisation de la solution en projets par domaine (ADR 0009, logique d'affaires testable : ADR 0008); le dossier du site est réorganisé (`Site/Site`, `Site/Site.Client`, `Site/Site.Test`), les autres projets seront créés au moment du besoin
- [x] Acheter le domaine et configurer Cloudflare
- [x] Valider l'exécution du CI sur GitHub Actions (le nom `ci.yaml` est conservé)
- [x] Article de blogue du Jalon 2
- [x] Réévaluer le placement du volet social : livré au Jalon 4

### Jalon 3 : Développement (16/11)
- [x] Interface en français, page À propos et pages d'erreur illustrées (404 et 500, avec scénarios tirés au hasard)
- [x] Première migration EF Core appliquée à la base de développement (valide aussi la collation du courriel)
- [x] Connexion de l'application à la base (Npgsql, certificat du serveur vérifié)
- [x] Catalogue : ajouter, modifier, retirer, noter, filtrer
- [x] Tests du domaine (remplacer les tests d'exemple)
- [x] Commits graduels et PR avec description

### Jalon 4 : Livraison finale (07/12)
- [x] Volet social (MVP) : amis, partage de collections (#26, #27, #36)
- [x] Corriger le bogue #159 : la page d'adieu réapparaît après une nouvelle connexion (refuser `/compte-supprime` comme adresse de retour)
- [x] Déploiement continu à chaque push sur `main` : image publiée, redéploiement et vérification de la version en ligne
- [x] Appliquer les migrations au démarrage de l'application
- [x] Vérification du courriel par un lien, avec envoi réel par un service transactionnel (ADR 0016 à 0018)
- [x] Application accessible en ligne pour la correction : retirer la restriction d'accès et activer le pare-feu applicatif
- [ ] Sauvegarde de la base de données, avec un essai de restauration
- [x] Adresse de courriel de contact sur le domaine
- [x] Pages de confidentialité et de conditions à jour (fournisseurs de courriel et suppression de compte)
- [ ] Documenter le retour à une version précédente
- [x] Article de blogue du Jalon 4 (#52)
- [x] Transcriptions sélectionnées (#68)
- [x] Bilan des problèmes (#69)
- [x] Profil : photo (téléversée ou reprise du fournisseur), nom d'affichage et retrait d'une connexion
- [x] Courriels des amitiés : avis d'une nouvelle demande et invitation d'une personne sans compte (#220)

### Après le cours (Jalon 5)
- [ ] Planificateur de soirées, calendrier de disponibilité et choix des jeux (#28, #43 à #45)
- [ ] Statistiques
- [ ] Intégration avec BoardGameGeek (#215)
- [ ] Cohérence visuelle et pages d'information (#142)
- [ ] Lenteur des écritures PostgreSQL : rétablir `synchronous_commit` (#168)

## 📅 Entrevues
- [ ] Mi-parcours : 20/11
- [ ] Finale : 14/12

## 💡 Idées / Rappels
- Ne pas oublier de vérifier la mise en page sur mobile.
- Ajuster les balises YAML si un nouveau menu est requis.
- Tester menu ToDo quand généré via Github.io
