---
title: "Déploiement continu : un feu vert qui ne prouvait rien"
date: 2026-11-30
draft: false
tags: ["Jalon 4", "CI/CD", "Production", "GitHub Actions"]
categories: ["Carnet de route"]
aliases: ["/posts/jalon-04/02-deploiement-continu-feu-vert-trompeur/"]
---

Depuis le 25 novembre, un envoi sur la branche principale lance les tests, publie l'image Docker et redéploie le site. La mise au point a produit quelques surprises. Elles ont un point commun : un voyant vert, ou une réponse normale, qui ne disait pas ce qu'on croyait.

## Le déploiement continu avec GitHub Actions

À chaque envoi sur la branche principale, GitHub Actions amène le code jusqu'au site en ligne, sans intervention manuelle. Les quatre étapes sont décrites dans le fichier `.github/workflows/ci.yaml` :

1. Les tests s'exécutent. Rien d'autre ne se passe s'ils échouent.
2. L'image est publiée sur GitHub Container Registry, avec les étiquettes `latest` et `sha-<commit>`.
3. Un déclencheur est appelé, et le serveur télécharge la nouvelle image et recrée le contenant.
4. Une vérification confirme que le site sert la nouvelle version.

Le déclencheur évite d'exposer l'outil de gestion des contenants à Internet : GitHub Actions ne fait qu'un appel authentifié, et le reste se passe à l'intérieur du réseau.

## Premier obstacle : l'appel pris pour celui d'un robot

La protection contre les robots de Cloudflare a bloqué l'appel lancé depuis les serveurs de GitHub. L'adresse d'un centre de données et le profil de la commande `curl` ont vraisemblablement suffi à le rendre suspect, et le forfait gratuit auquel je suis abonné ne permet pas d'ajouter une exception pour ce cas. Pour que la protection reste activée sur le reste de l'infrastructure, un petit relais intermédiaire reçoit l'appel, vérifie un jeton et le transmet. Même le relais a d'abord été bloqué, tant qu'il n'annonçait pas d'agent (`User-Agent`).

## Deuxième obstacle : le 200 qui venait de l'ancien contenant

La première vérification attendait que le site réponde `200`. Une exécution s'est terminée en vert, et l'assistant IA a déclaré le déploiement continu fonctionnel. Un peu plus tard, la date du build en place m'a montré que rien n'avait été redéployé : le déclencheur côté serveur appartient à **un contenant précis**, et un redéploiement manuel avait créé un nouveau contenant sans ce déclencheur. La réponse `200` venait du site déjà en marche.

Le correctif ([PR #174](https://github.com/jeison-souza/MeepleZone/pull/174) et [PR #175](https://github.com/jeison-souza/MeepleZone/pull/175)) :

- chaque build reçoit un numéro de version, par exemple `2026.11.25.162`, gravé dans l'image;
- le site le publie à l'adresse `/version` et l'affiche au bas du menu;
- GitHub Actions attend de recevoir **ce numéro précis**. Sinon, l'exécution échoue de façon visible.

Le redéploiement prend un certain temps : pendant le téléchargement de la nouvelle image, l'ancien contenant répond encore, puis le site est brièvement indisponible pendant la recréation. La vérification interroge donc `/version` à répétition : jusqu'à 30 essais, espacés de 15 secondes. Si le bon numéro n'est toujours pas apparu après environ sept minutes et demie, le déploiement est déclaré en échec.

Le journal d'une exécution montre alors toute la transition : l'ancien numéro, un `502` pendant la recréation, puis le nouveau numéro.

Plus tôt le même jour, une réponse ne venait même pas du site. Cloudflare Access, qui réservait alors l'accès au site à mon seul usage, renvoyait à la vérification une redirection `302` vers sa page de connexion. Le site était réellement en panne, mais la vérification ne pouvait pas le voir. Cloudflare Access a été retiré le 25 novembre; le coupe-feu applicatif géré de Cloudflare (*WAF*), actif par défaut, protège le site.

## Troisième obstacle : des PR au vert, une image impossible à construire

Le 30 novembre, l'ajout du traitement des images a modifié le `Dockerfile`. La commande `dotnet restore -r linux-x64` s'appliquait aussi au projet WebAssembly, qui cherchait alors un paquet inexistant (erreur `NU1102`). La vérification des PR ne construisait pas l'image : tout passait au vert, et l'erreur n'apparaissait qu'après la fusion. Les changements de trois PR ne se sont pas rendus en production.

Je m'en suis aperçu en comparant l'empreinte (*SHA*) et les étiquettes de l'image dans l'outil de gestion des contenants.

Le correctif ([PR #232](https://github.com/jeison-souza/MeepleZone/pull/232)) :

- la restauration se fait avec la publication, sans étape séparée;
- la vérification de chaque PR construit maintenant l'image, sans la publier, et s'assure que la bibliothèque native et ses dépendances s'y trouvent.

## Les versions

Une étiquette Git (`v0.3.0`) publie en plus une image numérotée, sans déploiement. La version `0.3.0` marque l'état du Jalon 3, accompagné de l'infrastructure de déploiement ajoutée juste après la remise. Revenir en arrière consiste à désigner une image `sha-<commit>` précédente. Ce retour arrière n'a pas encore été essayé.

## Ce que j'en retiens

- **Une vérification doit pouvoir échouer.** Si elle réussit aussi quand rien n'a changé, elle ne vérifie rien.
- **Demander une preuve propre à la version livrée.**
- **Tester le déploiement de bout en bout**, y compris les cas où une étape ne fait silencieusement rien.
- **Vérifier avant la fusion ce qui sera livré.** Une PR au vert ne dit rien de ce qu'elle ne construit pas.

Le 25 novembre, une [panne réseau sans lien avec GitHub Actions]({{< relref "01-redemarrage-serveur-site-introuvable.md" >}}) a donné au déploiement continu des allures de coupable.
