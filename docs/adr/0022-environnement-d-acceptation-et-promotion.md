# ADR 0022 : Environnement d'acceptation et promotion en production

- **Statut :** accepté
- **Date :** 2026-12-07

## Contexte

Jusqu'ici, toute fusion dans `main` publiait une image et la déployait en production, après les tests automatiques (livraison continue). Cela convient tant que chaque fusion est prête à être vue par les utilisateurs. Or la plupart des demandes de tirage sont des étapes intermédiaires : une fonctionnalité n'est montrée qu'une fois un ensemble cohérent de changements accumulé et son niveau de maturité jugé suffisant.

Il manque donc un endroit où voir et essayer ce qui est fusionné, avec une vraie base de données et de vrais fournisseurs d'identité, sans que les utilisateurs le voient. Il faut aussi que ce qui arrive en production soit exactement ce qui a été essayé, et non une nouvelle compilation du même code.

Contraintes :

- le projet n'a qu'une personne qui développe et qui approuve;
- la production doit continuer d'être déployée automatiquement une fois la décision prise;
- l'environnement d'essai ne doit pas être accessible depuis Internet, pour ne pas attirer de trafic automatisé inutile;
- le déploiement de la production doit rester vérifiable (numéro de version en ligne) et réversible.

## Options considérées

| Option | Avantages | Inconvénients |
|---|---|---|
| A. Branche `acc` fixe, avec une seconde demande de tirage de `acc` vers `main` | Modèle connu; la production suit `main` | Deux historiques à garder synchronisés; fusions répétées; le code qui arrive en production est recompilé; les demandes de tirage abandonnées restent en attente |
| B. `main` déploie automatiquement l'ACC; une promotion manuelle, avec approbation, met en production l'image déjà essayée | Une seule branche; la même image passe de l'ACC à la production; les demandes de tirage abandonnées ne coûtent rien; décision de promouvoir explicite et tracée | Un workflow de plus à maintenir; la production n'est plus à jour après chaque fusion |
| C. Promotion par simple étiquette Git, sans environnement d'approbation | Très léger | Aucune pause avant la production; la protection repose sur la discipline |
| D. Statu quo : tout en production | Aucune infrastructure | Aucun essai préalable; la production reçoit tout, y compris les étapes intermédiaires |

## Décision

**Option B.**

- **Un environnement d'acceptation (ACC)**, déployé automatiquement à chaque fusion dans `main` (après les tests). Il a sa propre base de données, ses propres comptes d'accès à la base et sa propre clé d'envoi de courriel. Il n'est pas accessible depuis Internet. Les fournisseurs d'identité sont les mêmes qu'en production, avec une adresse de retour de plus.
- **Un seul numéro de version par construction**, inscrit dans l'image (binaire, étiquette de l'image) et exposé par `/version`. Comme l'ACC n'est pas joignable par GitHub, un service interne lit son `/version` et le rapporte à un relais que la chaîne d'intégration interroge. La chaîne n'est verte que si l'ACC sert le numéro attendu.
- **Étiquettes d'image :** `main` publie `acc` et `sha-<commit>`; l'étiquette `latest` n'est plus publiée. La production lit l'étiquette `prod`, qui n'est jamais posée par `main`.
- **Promotion** par un workflow manuel, « Promouvoir en production », avec comme entrées une étiquette `vX.Y.Z` (obligatoire), un commit (par défaut, celui de l'image de l'ACC) et l'option de redéployer :
  - une première phase, sans effet, vérifie le format de l'étiquette et son absence, l'appartenance du commit à `main`, l'existence de l'image `sha-<commit>` et la présence de son numéro de version, puis résume la demande;
  - une seconde phase est liée à l'environnement GitHub `production`, qui exige l'approbation d'un réviseur (sans exception pour les administrateurs) et se limite à `main`;
  - après approbation, elle ajoute à l'image existante les étiquettes `prod` et `X.Y.Z` (aucune reconstruction), crée l'étiquette Git sur le commit avec le jeton du workflow (ce qui ne déclenche aucune autre chaîne), redéploie la production et vérifie que `/version` renvoie le numéro attendu.
- **Retour en arrière :** relancer la promotion avec une nouvelle étiquette et le commit antérieur. Les migrations de la base de données ne sont pas inversées.

## Conséquences

### Positives

- La production reçoit l'image exacte qui a été essayée sur l'ACC.
- La plupart des demandes de tirage n'ont aucun coût en aval : seule une promotion décide de ce qui est publié.
- Chaque version en production a une étiquette Git, une étiquette d'image et une approbation tracées.
- Le retour en arrière suit le même chemin que la promotion, en quelques minutes.
- Les erreurs de saisie (étiquette mal formée ou déjà utilisée) sont refusées avant l'approbation.

### Négatives

- La production n'est plus à jour automatiquement : il faut penser à promouvoir.
- Un environnement de plus à maintenir (base, comptes, clé de courriel, enregistrements DNS, certificat, un service de relais de version).
- La phase de préparation vérifie que l'image existe, mais pas que l'ACC l'exécute : promouvoir avant la fin du déploiement de l'ACC peut mettre en production une image pas encore essayée. La précaution actuelle est manuelle (attendre le déploiement de l'ACC).
- Les migrations avancent seulement : un retour en arrière du code peut s'exécuter contre un schéma plus récent, ce qui exige des migrations compatibles.
- Le quota d'envoi de courriel du fournisseur est partagé entre l'ACC et la production.
- Les images `sha-<commit>` doivent être conservées tant qu'un retour en arrière vers elles est possible : aucune n'est supprimée pour l'instant (voir plus bas).
- Promouvoir un commit met en production tout ce qui le précède dans `main`, et pas seulement sa propre modification : une correction urgente ne peut pas partir seule si `main` contient des changements non promus.

### Points écartés ou reportés

- **Correctif urgent :** aucune procédure à part. Le chemin normal (fusion, déploiement de l'ACC, promotion) prend une quinzaine de minutes, ce qui suffit tant que les changements non promus de `main` peuvent partir avec la correction. Si du travail non prêt s'accumule dans `main`, il faudra une branche à partir de la dernière étiquette de production et un assouplissement de la règle « le commit appartient à `main` ».
- **Rétention des images :** aucune suppression pour l'instant (l'image compressée pèse environ 71 Mo et le volume est faible). Si un nettoyage devient nécessaire, conserver les images portant une étiquette `X.Y.Z` et les vingt dernières `sha-<commit>`, faute de quoi le retour en arrière vers une version supprimée échoue.
- **Données de l'ACC :** base propre à l'ACC, alimentée par l'usage et par des données de test; pas de copie de la production, même anonymisée, par respect de la règle qui interdit les données de production dans les autres environnements et par prudence avec les renseignements personnels. Pour éprouver une migration, copier au besoin le schéma sans les données ou générer des données de test.
