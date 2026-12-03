---
title: "Des tables créées avec le mauvais compte"
date: 2026-11-27
draft: false
tags: ["Jalon 4", "PostgreSQL", "Migrations", "Sécurité"]
categories: ["Carnet de route"]
---

L'[ADR 0007](https://github.com/jeison-souza/MeepleZone/blob/main/docs/adr/0007-strategie-de-migrations.md) prévoit des comptes de base de données distincts : l'un déploie le schéma, l'autre fait tourner l'application avec le minimum de droits. Le 11 novembre, une migration appliquée avec un troisième compte, celui d'administration, a rappelé pourquoi la règle compte. Le problème est arrivé au Jalon 3, sur la base de développement.

## Le symptôme

Le lendemain, une requête avec le compte de déploiement a été refusée :

```text
permission denied for table jeu
```

La table existait bien. Cinq tables nouvelles (`jeu`, `jeu_mecanique`, `mecanique`, `mode_jeu` et `possession`) étaient dans le même cas.

## La cause

L'erreur est humaine. En développement, j'exécute à la main le script SQL idempotent des migrations. Cette fois-là, en le lançant pour tester la migration, j'étais connecté avec le compte d'administration, sans m'en rendre compte.

La conséquence vient d'une règle de PostgreSQL : une table appartient au compte qui la crée. Les droits accordés d'avance (`ALTER DEFAULT PRIVILEGES`) ne s'appliquent qu'aux objets créés par le compte pour lequel ils ont été définis, ici le compte de déploiement. Les cinq tables appartenaient donc au compte d'administration :

- le compte de déploiement ne pouvait pas les lire;
- le compte de l'application non plus. La fonction `has_table_privilege` répondait `false`.

Le site aurait échoué à la première lecture du catalogue.

## Le correctif

Avec le compte d'administration : rendre les tables au compte de déploiement, puis accorder au compte de l'application les droits de lecture et d'écriture.

```sql
ALTER TABLE jeu OWNER TO <compte_de_deploiement>;
GRANT SELECT, INSERT, UPDATE, DELETE ON jeu TO <compte_applicatif>;
```

Puis vérifier, au lieu de supposer :

```sql
SELECT tablename, tableowner FROM pg_tables WHERE schemaname = 'public';
SELECT has_table_privilege('<compte_applicatif>', 'public.jeu', 'SELECT');
```

## Comment l'éviter

- Commencer par `SELECT current_user;`. Les scripts de validation le font maintenant à la première ligne.
- Distinguer nettement, par le nom ou la couleur, les connexions enregistrées dans le client SQL.
- N'utiliser le compte d'administration que pour administrer.
- Là où c'est possible, retirer le geste manuel : depuis le 26 novembre, en production, l'application applique elle-même les migrations à son démarrage, avec le compte de déploiement. En développement, le script reste lancé à la main, et la vérification du compte courant y garde toute son importance.

Entre l'apparition de l'erreur et la validation réussie, environ cinq minutes se sont écoulées : le message était explicite, et le catalogue de PostgreSQL a montré aussitôt le mauvais propriétaire. La situation durait pourtant depuis la veille, sans que rien ne la signale. Ce que j'en retiens : dans PostgreSQL, le compte qui exécute une migration compte autant que son contenu.
