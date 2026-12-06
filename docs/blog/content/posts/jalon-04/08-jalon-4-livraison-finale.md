---
title: "Jalon 4 : la livraison finale"
date: 2026-12-05
draft: false
categories: ["Carnet de route"]
tags: ["Jalon 4", "Livraison", "CI/CD", "Production"]
---

Dernier jalon : une application en ligne, déployée automatiquement, et un retour sur toute la session.

## 1. L'application en ligne

MeepleZone est accessible à l'adresse [meeplezone.ca](https://meeplezone.ca), sans installation, avec un compte Google ou Microsoft.

Ce qu'il est possible d'y faire :

**Compte**

- voir et modifier son profil : nom d'affichage, photo et courriel, vérifié par un lien;
- associer d'autres fournisseurs de connexion, ou en retirer;
- supprimer son compte.

**Collection**

- chercher un jeu, l'ajouter, le créer, le noter, le modifier et le retirer;
- filtrer sa collection;
- être averti de l'existence de jeux semblables au moment de créer un jeu.

**Amis**

- envoyer une demande d'amitié par code ou par courriel, l'accepter, la refuser ou l'annuler, puis retirer un ami;
- être avisé par courriel d'une demande d'amitié, quand son courriel est vérifié;
- inviter à MeepleZone, par courriel, une personne qui n'a pas de compte;
- partager ou non sa collection avec ses amis, et consulter celle d'un ami qui la partage.

## 2. Le déploiement continu

Un envoi sur la branche principale qui touche le code lance les tests, publie une image Docker, redéploie le site et vérifie que la nouvelle version est bien servie. Le numéro de version est visible à l'adresse [/version](https://meeplezone.ca/version) et au bas du menu.

La mise au point est racontée dans [Déploiement continu : un feu vert qui ne prouvait rien]({{< relref "/posts/jalon-04/04-deploiement-continu-feu-vert-trompeur.md" >}}), et la panne survenue le même jour dans [Un serveur redémarré, un site introuvable]({{< relref "/posts/jalon-04/01-redemarrage-serveur-site-introuvable.md" >}}).

Fichiers : [chaîne CI/CD](https://github.com/jeison-souza/MeepleZone/blob/main/.github/workflows/ci.yaml) et [Dockerfile](https://github.com/jeison-souza/MeepleZone/blob/main/code%20source/MeepleZone/Dockerfile).

## 3. Ce qui reste inachevé

Plusieurs éléments restent à faire :

- le planificateur de soirées, avec le calendrier de disponibilité et la proposition de jeux, qui n'a pas été commencé ([issue #43](https://github.com/jeison-souza/MeepleZone/issues/43) et [issue #28](https://github.com/jeison-souza/MeepleZone/issues/28));
- l'importation de jeux à partir de BoardGameGeek ([issue #215](https://github.com/jeison-souza/MeepleZone/issues/215));
- la cohérence visuelle et la révision des pages d'information ([issue #142](https://github.com/jeison-souza/MeepleZone/issues/142));
- le retour à une version précédente, prévu mais jamais essayé;
- la lenteur des écritures dans la base de données, contournée par un réglage temporaire ([issue #168](https://github.com/jeison-souza/MeepleZone/issues/168)).

Ces travaux sont reportés après le cours.

## 4. Ce que ce projet m'a appris

Certains apprentissages sont difficiles à nommer ou à mesurer : ils s'ajoutent aux connaissances, parfois de façon imperceptible. Quelques-uns méritent tout de même d'être soulignés.

Le projet m'a d'abord forcé à travailler activement avec un outil d'IA. Je ne crois pas que, de moi-même, je me serais aventuré si tôt à créer quelque chose d'une telle envergure. Une bonne partie de ce que j'ai appris ici me suit déjà dans ma vie professionnelle, et je crois réellement que j'exerce mieux mon métier grâce à cela.

J'ai aussi vécu des situations que j'aurais difficilement rencontrées, ou que je ne me serais pas risqué à essayer, comme la rédaction d'un blogue technique, ou les vérifications et les validations qu'exige la véritable mise en production d'un site. Ces aspects ne relèvent pas de mes fonctions actuelles, ou je peux rarement m'y engager aussi complètement que dans le cadre de ce projet.

Je n'aurais sans doute pas non plus osé utiliser GitHub aussi pleinement : la gestion de projet, les issues, les gists, la feuille de route. J'ai trouvé cela très intéressant et je compte bien continuer, pour compléter ce projet et ceux qui viendront.

J'emporte également un autre bagage : l'expérience d'avoir porté plusieurs chapeaux, tour à tour architecte, responsable de projet, rédacteur, analyste et développeur. Une telle expérience ne se présenterait pas dans le monde réel, du moins pas aussi intensément ni en si peu de temps. Elle m'aidera à mieux me mettre à la place de mes collègues et à mieux collaborer avec mon équipe.

Il reste sans doute bien d'autres apprentissages, que je ne remarquerai que le jour où j'aurai à m'en servir de nouveau.

## 5. Pour aller plus loin

- [L'IA au fil de la session]({{< relref "/posts/jalon-04/07-ia-au-fil-de-la-session.md" >}}), avec les transcriptions
- [Bilan des problèmes de la session]({{< relref "/posts/jalon-04/06-bilan-des-problemes.md" >}})
- [Les bibliothèques et les outils open source]({{< relref "/posts/jalon-04/05-bibliotheques-open-source.md" >}})
