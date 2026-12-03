---
title: "Une demande de fusion acceptée par erreur"
date: 2026-11-28
draft: false
tags: ["Jalon 4", "Git", "Flux de travail"]
categories: ["Carnet de route"]
---

Un petit incident de gestion du code source, sans dégâts, arrivé au Jalon 3.

## Le contexte

Le Jalon 2 était remis et attendait l'évaluation du professeur. Le temps étant compté, pas question de rester les bras croisés : le travail du Jalon 3 a continué en parallèle, en local et sur des branches. La branche principale, elle, devait continuer de montrer le Jalon 2. La règle : le travail pouvait être proposé en PR, mais **sans fusion**. Les *commits* s'accumulaient donc en attendant de pouvoir y entrer, et la PR #122 était la première de la file.

Travailler ainsi a un coût, modeste mais réel, comme on le verra plus loin.

## L'incident

La [PR #122](https://github.com/jeison-souza/MeepleZone/pull/122), qui ajoutait le catalogue de jeux dans EF Core (environ 3 250 lignes ajoutées, dont plus de la moitié générées : migrations et scripts SQL), a été fusionnée le 11 novembre à 15 h 48 (heure du Québec), moins d'une heure après son ouverture. La cause est, là encore, une erreur humaine : un clic mal placé, fait sur le mauvais écran de GitHub.

## La décision

Deux options : annuler la fusion par un *commit* d'annulation (`git revert`), ou la laisser. L'intégration continue de la PR était au vert. La fusion a été laissée en place, jugée sans conséquence.

La raison est simple : rien de grave n'était arrivé. La branche principale montrait un peu plus que le Jalon 2, soit le catalogue de jeux, sans rien casser.

## La suite

Le même jour, une branche a été créée à partir d'une base qui ne contenait pas encore le catalogue : il lui manquait les entités dont elle avait besoin. Je l'ai remarqué dans Visual Studio. La branche a été recréée sur la bonne base, sans conflit ni perte. C'est le risque concret des branches en attente : il faut savoir sur quoi chacune repose.

## Comment l'éviter

- Une consigne écrite ne retient pas un clic. Il faut que l'outil le retienne : laisser la PR en **brouillon** (*draft*) tant qu'elle ne doit pas être fusionnée, ce qui désactive le bouton de fusion.
- Pour geler une version à évaluer, une **étiquette Git** sur la branche principale permet de désigner l'état exact, quoi qu'il arrive ensuite.

Contraste avec un autre épisode, où la branche principale a été [réécrite deux fois]({{< relref "/posts/jalon-03/04-une-ligne-de-trop-reecrire-la-branche-principale.md" >}}) : la bonne réponse à une erreur dépend de ce qu'elle coûte à laisser en place.
