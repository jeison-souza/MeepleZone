---
title: "Un serveur redémarré, un site introuvable"
date: 2026-11-26
draft: false
tags: ["Jalon 4", "Production", "Réseau", "Débogage"]
categories: ["Carnet de route"]
---

Le 25 novembre, en pleine mise en place du déploiement continu, le site s'est mis à répondre `502 Bad Gateway`. Tout accusait la chaîne de déploiement. La cause était ailleurs.

## Le symptôme

Le journal du contenant disait que l'application avait démarré et qu'elle écoutait sur son port. Le serveur mandataire (*proxy*) répondait pourtant 502. De l'extérieur, la protection d'accès placée devant le site renvoyait une redirection vers sa page de connexion, que le site soit en marche ou non. Il a fallu la retirer temporairement pour voir le même 502 des deux côtés.

## Les fausses pistes

Ma première idée : quelque chose avait mal compilé. La journée avait apporté des changements importants et le déploiement automatique était tout neuf pour moi.

La chronologie désignait aussi la nouveauté : le site fonctionnait le matin, avant que le déploiement automatique recrée le contenant. Les soupçons sont donc allés, tour à tour, vers le déclencheur du déploiement, l'image publiée et la façon dont le contenant avait été recréé.

Une erreur de méthode a prolongé la recherche : après les redéploiements du matin, seul l'état du contenant et son journal avaient été vérifiés, jamais la réponse du site.

Entre le moment où le 502 a été remarqué, au milieu de l'après-midi, et le retour du site, en début de soirée, environ trois heures et demie se sont écoulées, dont une pause d'à peu près deux heures.

## La localisation

Un essai depuis le contenant du serveur mandataire a donné une réponse plus précise que le 502 :

```text
connect to <adresse du site> port 8080 failed: No route to host
```

Ce n'est pas un refus de connexion : personne ne répondait à cette adresse. Le problème se situait donc dans le réseau, sous l'application.

J'ai alors avancé l'hypothèse décisive : une interface réseau virtuelle, nécessaire au contenant, n'avait peut-être pas été remontée correctement au dernier redémarrage du serveur. La commande `ip -d link show` l'a confirmé. L'interface existait sous le bon nom, mais elle était du **mauvais type** (un agrégat de liens vide, sans carte physique), donc sans signal (`NO-CARRIER`).

## La cause

Le jour même, j'avais mis à jour le système du serveur, qui avait redémarré, probablement pour la première fois depuis l'ajout du script de démarrage qui crée cette interface. Le script disait, en substance :

```sh
ip link show <interface> >/dev/null 2>&1 || ip link add ...
```

Il ne créait l'interface que si aucune interface de ce nom n'existait. Une interface du mauvais type portait déjà le nom : le script la croyait en place et passait. Ce qui l'avait créée n'a pas été déterminé.

## Le correctif

Le script vérifie maintenant le **type** de l'interface, et non seulement son nom :

```sh
if ! ip -d link show <interface> 2>/dev/null | grep -q "vlan .*id <numéro>"; then
  ip link delete <interface> 2>/dev/null
  ip link add ...
fi
ip link set dev <interface> up
```

Après la recréation de l'interface et un redéploiement du contenant, le site est revenu.

C'est le script corrigé lui-même qui a rétabli l'interface. Le serveur n'a pas redémarré depuis. Alors, je me croise les doigts jusqu'à la prochaine mise à jour du serveur.

## Ce que j'en retiens

- **Un script de démarrage n'est pas testé tant que la machine n'a pas redémarré.**
- **Vérifier l'état voulu, pas la présence d'un nom.**
- **Après un déploiement, interroger le site lui-même.** Un contenant « en marche » ne dit rien sur ce que voit la personne qui visite le site.
- **Quand rien n'a changé dans l'application, demander ce qui a changé autour d'elle**, ici un redémarrage.

## Ce qui aurait fait gagner du temps

Avoir les idées plus claires et, au minimum, dire à l'assistant IA que je venais de mettre à jour le serveur. Deux autres choses ont compliqué le diagnostic :

- le contenant est très verrouillé : même un `ping` n'y était pas disponible pour faire un essai;
- je n'imaginais pas qu'un 502 pouvait cacher une adresse injoignable. Pour moi, ce code signalait seulement un problème de configuration.
