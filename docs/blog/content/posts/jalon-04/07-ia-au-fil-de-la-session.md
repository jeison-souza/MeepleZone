---
title: "L'IA au fil de la session : tâches, résultats, surprises"
date: 2026-12-03
draft: false
tags: ["Jalon 4", "Intelligence artificielle", "Processus"]
categories: ["Carnet de route"]
---

Deux articles ont déjà décrit les [premiers pas et les précautions]({{< relref "/posts/jalon-03/01-utiliser-ia-premiers-pas-et-precautions.md" >}}) puis le [travail en équipe]({{< relref "/posts/jalon-03/02-utiliser-ia-travailler-en-equipe.md" >}}). Celui-ci fait le bilan de toute la session : à quoi l'assistant (Claude, dans Claude Code) a servi, avec quels résultats, où il a surpris ou déçu, et comment la façon de travailler a changé. Les transcriptions publiées permettent de le vérifier.

## 1. Les tâches confiées

| Tâche | Part de l'assistant | Ma part | Résultat |
|---|---|---|---|
| Architecture et ADR | Comparer, contester, rédiger | Proposer, contester, décider | Vingt ADR |
| Schéma de données | Proposer, rédiger | Contester, valider, approuver | Schéma commenté et script SQL |
| Code C# | Expliquer, tester, valider | Écrire le code, contester, valider | Lent, mais permet d'essayer de nouvelles façons de réaliser une même tâche |
| Tests unitaires | Écrire, exécuter, valider, contester | Écrire, relire, exécuter, contester | 1 567 tests réussis au 2 décembre |
| Validation SQL | Rédiger les scripts | Les exécuter, vérifier les résultats | 365 cas vérifiés dans la base de développement |
| Interface utilisateur | Écrire les pages, tester | Relire, contester, monter en compétence | Rapide, mais difficile à juger sans maîtriser MudBlazor |
| Intégration et déploiement continus | Concevoir, écrire les étapes | Proposer, configurer le serveur, valider | Déploiement automatique depuis le 25 novembre |
| Suivi du projet | Tenir le tableau, les issues et l'échéancier, rappeler à l'ordre | Prioriser, contester, approuver | 99 issues, dont 67 fermées, et 156 PR fusionnées |
| Notes et mémoire | Rédiger, actualiser et respecter les notes | Exiger, relire, approuver | Environ 105 fichiers Markdown; un projet cohérent et uniforme |
| Blogue et documents de remise | Brouillons, traduction en français | Proposer, réviser, approuver | 18 articles publiés, celui-ci inclus |

## 2. Ce qui a changé dans ma façon de travailler

La confiance n'est pas venue d'un coup, et la façon de travailler a suivi. La session se lit en cinq temps; chaque transcription en illustre un.

### Début octobre : fixer les limites

Au départ, j'ai peu confiance. Je vérifie tout deux fois, j'approuve les commandes une à une et je marche sur des œufs. C'est aussi le temps de faire connaissance, de configurer l'environnement et de trouver comment travailler ensemble.

Le 7 octobre, l'assistant doit ouvrir sa première PR, dans le dépôt privé de mes notes. La condition est posée d'emblée : il peut la créer, pas la fusionner. Il signale que la règle en place le lui permettrait quand même et propose de réserver la fusion à mon compte. Le jeton d'accès est saisi hors de la conversation, dans une variable d'environnement. La PR ouverte, il tente de la fusionner pour vérifier : le serveur refuse. On voit aussi dans ses commits la ligne de co-auteur dont [les suites ont fait l'objet d'un article]({{< relref "/posts/jalon-03/04-une-ligne-de-trop-reecrire-la-branche-principale.md" >}}).

> « Mon idée est que tu crées la PR, mais que je sois la seule personne à pouvoir l'approuver. »

Transcription : [la première PR de l'assistant](https://gisthost.github.io/?6840a948f36f2312959e2cf9f53fe144/index.html).

### Octobre : discuter avant de construire

La confiance vient d'abord pour la discussion, pas pour l'action : l'assistant sert à examiner les options, je tranche, et les documents restent en brouillon, hors du dépôt, tant que je ne les ai pas relus.

La conversation sur le schéma de données commence par un frein. Pour consacrer une session au seul schéma, j'y colle une consigne venue d'une autre session. Comme souvent au début, elle est mal formulée et laisse trop de marge à l'interprétation : l'assistant se met aussitôt au travail pour dessiner. Quatre secondes plus tard, je l'interromps : « Avant de te lancer à dessiner, discutons. »

Deux jours plus tard, la discussion porte sur la suppression d'un compte. Je décide que les jeux partagés sont conservés et rendus anonymes. J'ajoute une règle que la première proposition ne couvrait pas : avant d'effacer un jeu jamais validé, vérifier que personne d'autre ne l'utilise. L'assistant relève alors un cas manqué (un jeu modifié après sa validation redevient en attente tout en restant dans d'autres collections), et recommande de laisser le créateur vide, sans nouveau compte technique. J'insiste pour un compte « Utilisateur supprimé », qui simplifie les requêtes, et il l'applique. L'assistant m'aide aussi à interpréter des textes officiels et de la documentation (la Loi 25, les identifiants de compte chez Microsoft et Google), ce qui permet de décider de façon plus éclairée. Même à ce stade, ce qui est produit reste ma décision.

> Moi : « D'accord, mais il faut vérifier que le jeu n'est utilisé par personne d'autre, une règle d'affaires à créer. »
>
> L'assistant, plus tard : « J'applique maintenant ta décision de l'utilisateur “Utilisateur supprimé”, qui simplifie aussi la base de données : le créateur ne peut plus être vide. »

Transcription : [le schéma de données et la suppression d'un compte](https://gisthost.github.io/?76658bb3cf5af7ea36c073ef1b00b8c7/index.html) (deux extraits d'une même session).

### Mi-octobre : écrire le code, faire relire

J'écris moi-même le code et je lui en confie la relecture. La confiance monte d'un cran quand il trouve ce qui m'avait échappé.

Le 20 octobre, l'assistant valide le code que je viens d'écrire pour une étape du modèle de données. Les 175 tests sont au vert. Pourtant, un simple copier-coller a laissé le mauvais nom de table dans une clé étrangère, et ce nom a été repris dans le test, qui confirme donc l'erreur. Une tête fatiguée ne l'a pas vue; l'assistant la met en évidence. La séance rappelle pourquoi la règle convenue compte : [la valeur attendue d'un test vient du schéma publié, jamais du code testé]({{< relref "/posts/jalon-03/03-tester-ef-core-modele-sans-base-schema-avec-base.md" >}}). La même séance transforme des défauts de mise en forme en erreurs de compilation.

> « Oups, maudit copier-coller... Corrigé. »

Transcription : [la relecture des tests](https://gisthost.github.io/?8404c01cdfb21fb876901ce8a6a05287/index.html).

### Novembre : changer une décision, déboguer soi-même

Je délègue davantage : pour les écrans, il écrit et je relis. Pour comprendre le code, en revanche, je garde les mains dessus.

Deux transcriptions ont été publiées au Jalon 3 :

- [la décision de l'ADR 0015](https://gisthost.github.io/?0876ce2255bf4a8ed3aa88f46d1e4b14/index.html) : une question sur les fautes de frappe change le motif principal de la décision, qui devient la prévention des doublons;
- [le débogage guidé du bogue #159](https://gisthost.github.io/?d05c2d38df0d8727f8a020bb4f2b0a45/index.html) : je débogue dans Visual Studio, l'assistant guide et explique.

### Fin novembre : déléguer davantage, vérifier quand même

Aujourd'hui, la confiance repose sur des règles écrites plutôt que sur la surveillance de chaque geste, et la revue comme la fusion de chaque PR restent toujours à moi.

À ce stade, plusieurs sessions spécialisées travaillent en parallèle (données et domaines, interface, courriel, déploiement continu, blogue), les opérations Git passent par des scripts et chaque demande est suivie dans une liste de tâches. Le 30 novembre, j'active le mode automatique, désactivé jusque-là. Dans ce mode, la session peut lire des fichiers et exécuter des scripts sans m'interrompre à tout moment pour demander la permission de lire tel fichier ou d'écrire telle note. J'ai maintenant confiance que la tâche déléguée sera bien exécutée : la session fait la part qui lui revient et m'attend pour la mienne, comme la prise de décisions, par exemple le choix de la bibliothèque de traitement des images ou les brouillons à supprimer.

L'extrait de ce jour-là montre les deux côtés. En mettant à jour mes dépôts, l'assistant signale une modification de sa propre configuration de sécurité qu'il n'a pas faite et demande si elle est voulue. Puis il annonce la mise à jour terminée, alors qu'un seul des deux dépôts l'est : je remarque qu'il manque des ADR, il reconnaît l'oubli et le corrige.

> L'assistant : « À vérifier : le fichier `.claude/settings.json` de la racine contient une modification non validée que je n'ai pas faite. »
>
> Moi : « Oui, c'était moi. »
>
> Moi, plus tard : « Je ne crois pas que la racine soit à jour. »

Transcription : [la mise à jour des deux dépôts](https://gisthost.github.io/?35c67fd642bc4a2beb904abb3f56fb54/index.html).

Les passages cités sont traduits du portugais, la langue de la conversation. Dans les transcriptions, certains éléments sont remplacés par des marqueurs entre crochets et les avis automatiques de l'outil sont retirés.

## 3. Où il a surpris

- il propose des pistes non envisagées et relève des cas oubliés (la suppression d'un jeu encore utilisé);
- il reconnaît ses erreurs quand elles sont montrées;
- il permet de produire une documentation qu'une personne seule n'aurait pas écrite;
- il produit des PR de meilleure qualité que les miennes, avec des commentaires pertinents et très détaillés;
- il permet un suivi du projet beaucoup plus riche : il aide à retrouver les notes prises à des dates antérieures, rappelle les décisions encore ouvertes sur lesquelles il reste à travailler ainsi que l'ordre dans lequel les tâches doivent être faites, et il signale quand je commence à m'éloigner de l'objectif principal, livrer le site à la date prévue.

## 4. Où il a déçu

- il affirme avec assurance avant d'avoir vérifié;
- il oublie parfois une consigne importante, pourtant écrite;
- il peut s'enfermer dans une mauvaise piste, il faut faire attention;
- il lui arrive de déclarer qu'une chose fonctionne sans en avoir la preuve;
- il insiste parfois sur un point sans importance et me fait perdre un temps considérable à le convaincre du contraire.

## 5. Ce que je garderais

Malgré ces limites, je garderais la façon de travailler atteinte à la fin : des règles écrites, une preuve demandée et des décisions qui restent les miennes.

L'assistant m'a permis d'aller plus loin que si j'avais travaillé sans aide, surtout pour la documentation, la relecture et le suivi du projet. Il ne remplace pas pour autant la compréhension : sans maîtriser un sujet, comme MudBlazor pour l'interface, il est difficile de juger ce qu'il produit. La confiance s'est construite par étapes, et elle ne dispense pas de vérifier.

L'assistant reste un outil, comme l'autocomplétion de Visual Studio : un outil extrêmement puissant, certes, mais qui doit être guidé et supervisé pour ne pas créer n'importe quoi, n'importe comment, sans contrôle. L'expérience compte encore beaucoup, et le travail d'équipe avec l'assistant s'est révélé essentiel pour moi.
