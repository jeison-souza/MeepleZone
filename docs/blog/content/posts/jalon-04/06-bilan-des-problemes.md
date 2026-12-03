---
title: "Bilan des problèmes de la session"
date: 2026-12-02
draft: false
tags: ["Jalon 4", "Bilan", "Débogage"]
categories: ["Carnet de route"]
---

Voici une liste non exhaustive des problèmes rencontrés depuis le Jalon 1 : ceux qui ont mérité d'être racontés, chacun avec son article, à peu près dans l'ordre chronologique. La fin de l'article revient sur ceux qui ont coûté le plus de temps et sur ce qui serait fait autrement.

## La liste

| Période | Problème | Récit | Aujourd'hui, pour l'éviter ou le trouver plus vite |
|---|---|---|---|
| Début de la session | L'assistant a lu des documents personnels au-delà du nécessaire | [Premiers pas et précautions]({{< relref "/posts/jalon-03/01-utiliser-ia-premiers-pas-et-precautions.md" >}}) | Limiter les dossiers et les permissions avant la première conversation |
| Jalon 1 | Le volet social entre dans le produit minimal viable après la rétroaction | [Périmètre révisé]({{< relref "/posts/jalon-01/04-approbation-et-perimetre-revise.md" >}}) | Valider le périmètre le plus tôt possible |
| Jalon 2 | Un menu qui ne s'ouvrait pas, sans message d'erreur | [Article du Jalon 2]({{< relref "/posts/jalon-02/01-architecture-et-donnees.md" >}}) | Isoler le composant et lire sa documentation, ou son code, dès le premier échec |
| Jalons 2 et 3 | Fichier de consignes effacé par une commande, approbations trop nombreuses, notes devenues fausses | [Premiers pas et précautions]({{< relref "/posts/jalon-03/01-utiliser-ia-premiers-pas-et-precautions.md" >}}) | Outil d'édition qui montre les différences, scripts regroupant les gestes répétés, notes mises à jour au moment de la décision |
| Jalons 2 et 3 | Tests au vert qui confirmaient une erreur copiée; limites des tests sans base | [Tester EF Core]({{< relref "/posts/jalon-03/03-tester-ef-core-modele-sans-base-schema-avec-base.md" >}}) | Tirer l'attendu du schéma publié et valider contre une vraie base |
| Jalons 2 et 3 | Du texte ajouté par erreur à l'historique public, trois fois | [Une ligne de trop dans l'historique]({{< relref "/posts/jalon-03/04-une-ligne-de-trop-reecrire-la-branche-principale.md" >}}) | Améliorer les règles de l'assistant et les imposer dans sa configuration |
| Jalon 3 | Une demande de fusion acceptée par erreur | [Une fusion par erreur]({{< relref "/posts/jalon-04/03-pull-request-fusionnee-par-erreur.md" >}}) | Laisser en brouillon ce qui ne doit pas être fusionné |
| Jalon 3 | Des tables créées avec le mauvais compte de base de données | [Le mauvais compte]({{< relref "/posts/jalon-04/02-tables-creees-avec-le-mauvais-compte.md" >}}) | Vérifier le compte courant avant toute écriture; automatiser les migrations |
| Jalon 3 | Mise en production : plusieurs réglages découverts en cours de route | [Le développement avance, et la production aussi]({{< relref "/posts/jalon-03/06-developpement" >}}) | Essayer tôt un déploiement complet, et lire les journaux au niveau détaillé |
| Jalon 3 | Écritures lentes de la base sur un stockage partagé | [Le développement avance, et la production aussi]({{< relref "/posts/jalon-03/06-developpement" >}}) | Mesurer le disque avant d'y installer une base |
| Jalon 3 | Retour sur la page d'adieu après une nouvelle connexion | [Localiser un bogue avec le débogueur]({{< relref "/posts/jalon-03/05-retour-page-adieu-debogueur" >}}) | Se demander quelles pages ne doivent jamais servir d'adresse de retour |
| Jalon 4 | Déclencheur bloqué, vérification au vert sans redéploiement | [Un feu vert qui ne prouvait rien]({{< relref "/posts/jalon-04/04-deploiement-continu-feu-vert-trompeur.md" >}}) | Exiger le numéro de la version livrée |
| Jalon 4 | Site introuvable après le redémarrage du serveur | [Un serveur redémarré]({{< relref "/posts/jalon-04/01-redemarrage-serveur-site-introuvable.md" >}}) | Essayer les scripts de démarrage par un redémarrage planifié |
| Jalon 4 | Des PR au vert, mais une image impossible à construire | [Un feu vert qui ne prouvait rien]({{< relref "/posts/jalon-04/04-deploiement-continu-feu-vert-trompeur.md" >}}) | Construire l'image dès la PR |

## Ceux qui ont coûté le plus de temps

### Une ligne de trop dans l'historique

Retirer une ligne a demandé de réécrire la branche principale à deux reprises, à trois semaines d'intervalle. La consigne était écrite, mais un rappel automatique de l'outil l'a emporté. Un réglage de configuration a ensuite réduit le risque, sans l'éliminer.

**Ce que je ferais aujourd'hui :** laisser l'historique tel quel. J'ai paniqué pour pas grand-chose : ce n'était pas la fin du monde. Je ferais plutôt plus attention avant de fusionner, ce que je fais depuis. Quand le problème est revenu une autre fois, le texte a été corrigé et la trace est restée visible dans l'historique. Cela fait partie du travail. J'étais trop puriste.

Cette panique, cette peur d'un tabou, m'a coûté des jours à me casser la tête alors que le projet aurait pu avancer. Est-ce que j'ai évolué depuis? Je crois que oui.

### Le menu qui ne s'ouvrait pas

Aucun message d'erreur, et l'environnement de l'assistant démarrait l'application de façon intermittente. La répétition a duré plus de quatre heures avant d'être interrompue. La solution est venue de la lecture du code source de la bibliothèque.

**Ce que je ferais aujourd'hui :** ne plus laisser l'assistant en pilotage automatique. Il corrigeait un bogue d'interface pendant que j'étais pris par d'autres tâches d'architecture et de développement, et je n'ai pas vu que le pauvre tournait en boucle, probablement sans fin. Depuis, les consignes limitent le temps consacré aux essais, je suis de plus près le déroulement des débogages et je participe activement à leur résolution. Comme je connais peu Blazor, il faut toujours travailler ensemble.

### L'interface réseau après le redémarrage

Environ trois heures et demie entre la panne remarquée et le retour du site, dont une pause d'à peu près deux heures. Une bonne partie du temps restant est allée à soupçonner le déploiement continu, parce qu'il était la nouveauté.

**Ce que je ferais aujourd'hui :** m'acharner moins sur le premier suspect et chercher vite des faits qui permettent d'en éliminer. Commencer par la base, comme ce qui a finalement réglé le problème : la machine a-t-elle une adresse IP, le réseau fonctionne-t-il, les éléments communiquent-ils entre eux? Puis remonter la chaîne jusqu'au vrai coupable.

## Un motif qui revient

Ne rien tenir pour acquis. Parfois, le coupable était un élément insoupçonné, simplement parce qu'il avait déjà fonctionné et qu'il n'y avait, en apparence, aucune raison qu'il ne fonctionne plus. Une fois la cause comprise, elle était évidente, et je me suis senti un peu bête de ne pas y avoir pensé plus tôt.

La leçon qui revient : valider chaque couche, même quand cela paraît idiot ou ressemble à une perte de temps. Vérifier que toutes les pièces fonctionnent semble plus long, mais fait gagner du temps et évite de tourner en rond.
