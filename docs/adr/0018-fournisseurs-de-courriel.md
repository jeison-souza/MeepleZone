# ADR 0018 : Fournisseurs pour l'envoi et la réception des courriels

- **Statut :** accepté
- **Date :** 2026-11-28

## Contexte

L'application doit envoyer des courriels, à commencer par le lien de vérification du courriel du compte ([ADR 0017](0017-verification-du-courriel.md)). Les pages d'information doivent aussi offrir une adresse de contact du domaine, notamment pour les demandes liées aux renseignements personnels.

Le domaine n'a actuellement aucun service de courriel : il publie un enregistrement SPF qui interdit tout envoi (`v=spf1 -all`) et une politique DMARC `p=reject`. Le domaine canonique est `meeplezone.ca` ([ADR 0003](0003-domaine-canonique.md)) et sa zone DNS est gérée chez Cloudflare.

Le volume attendu est faible. Un envoi doit arriver de façon fiable, le coût doit rester nul ou presque, et le secret donné à l'application doit permettre le moins possible. Il faut choisir un service pour l'envoi et un autre moyen, ou le même, pour la réception.

## Options considérées

### Envoi

| Option | Avantages | Inconvénients |
|---|---|---|
| A. Resend (service d'envoi transactionnel) | Offre gratuite (3 000 courriels par mois, 100 par jour); API HTTPS, utilisable sans bibliothèque supplémentaire; suivi de chaque envoi | Compte de plus; données de compte et journaux conservés aux États-Unis, pendant 30 jours pour les journaux; plafond quotidien |
| B. Hébergement mutualisé déjà payé (InMotion Hosting), par SMTP | Aucun coût ni nouveau fournisseur; service conservé à long terme; vraie boîte de courriel; limite de 250 courriels par heure selon la documentation de l'hébergeur | Conçu d'abord pour des boîtes de personnes; mot de passe de boîte à confier à l'application; adresse IP d'envoi partagée; bibliothèque SMTP probable; suivi des envois limité |
| C. Cloudflare Email Sending | Même fournisseur que le DNS; API et SMTP | En version bêta; un forfait payant est requis pour écrire à n'importe quel destinataire |
| D. Amazon SES | Coût par courriel très faible | Mise en place d'un compte infonuagique, plus lourde pour ce volume; aucun quota gratuit permanent |
| E. Autres services transactionnels (Brevo, Postmark, SMTP2GO) | Offres gratuites | Plafonds ou conditions moins favorables : 100 courriels par mois chez Postmark, 1 000 chez SMTP2GO; mention du fournisseur dans les courriels gratuits de Brevo |

Les prix et les limites ont été consultés le 28 novembre 2026 et peuvent changer.

### Réception

Il doit être possible de répondre aux personnes qui écrivent, surtout pour le soutien, idéalement avec l'adresse du domaine.

| Option | Avantages | Inconvénients |
|---|---|---|
| F. Cloudflare Email Routing vers une boîte Gmail existante | Gratuit; mise en place rapide; même fournisseur que le DNS; tout se lit dans une boîte déjà consultée | Redirection seulement : les réponses partent de l'adresse de cette boîte. Pour la fonction qui permet de répondre avec l'adresse du domaine (« Envoyer des courriels en tant que »), Google [annonce le retrait](https://support.google.com/mail/answer/17101213) pour les adresses de tiers en janvier 2027 |
| G. Boîtes chez l'hébergement mutualisé déjà payé (InMotion Hosting) | Vraies boîtes : réception et réponse avec l'adresse du domaine, par le Web ou un logiciel de courriel; aucun coût supplémentaire | Boîte de plus à surveiller et à protéger; enregistrements DNS à copier à la main; dépendance de plus pour le domaine |
| H. Google Workspace | Réponse depuis Gmail avec l'adresse du domaine | Abonnement payant |

## Décision

**Envoi : option A, Resend.** L'application l'appelle par son API HTTPS, derrière une interface du code, de sorte qu'un changement de fournisseur ne touche ni la logique d'affaires ([ADR 0008](0008-logique-d-affaires-testable.md)) ni les écrans. L'hébergement mutualisé reste une solution de rechange.

- Les courriels partent d'un sous-domaine réservé à cet usage, avec l'expéditeur `ne-pas-repondre@notifications.meeplezone.ca`. La réputation d'envoi reste ainsi séparée de celle du domaine principal.
- Le sous-domaine est authentifié par DKIM et SPF. La politique DMARC `p=reject` est conservée.
- Le suivi des ouvertures et des clics est désactivé.
- Chaque environnement a sa propre clé, limitée à l'envoi si le service le permet. Les clés sont conservées dans les secrets, jamais dans le dépôt.
- En développement, le message est écrit dans le journal de l'application par défaut, sans envoi.
- Sans clé configurée, l'application démarre et indique que l'envoi n'est pas disponible.

**Réception : option F, comme première étape.** Les adresses `support@meeplezone.ca` et `confidentialite@meeplezone.ca` sont redirigées vers une boîte Gmail existante, et les réponses partent de cette boîte. La zone DNS reste chez Cloudflare. Aucune adresse attrape-tout n'est configurée. Le domaine `meeplezone.com` ne reçoit ni n'envoie de courriel.

Ce choix sera revu avant janvier 2027, ou plus tôt si les réponses doivent partir de l'adresse du domaine. L'option G est alors la suite prévue : les adresses restent les mêmes, et seuls la redirection et les enregistrements DNS changent.

L'envoi est mis en place en premier, puis la réception.

## Conséquences

### Positives

- Aucun coût au volume prévu.
- La vérification du courriel devient possible.
- Le fournisseur d'envoi se remplace en changeant l'adaptateur et la configuration.
- Les adresses de contact du domaine reçoivent des courriels sans coût supplémentaire ni boîte de plus à surveiller.
- L'envoi automatique et la réception sont séparés : un problème dans l'un n'arrête pas l'autre.

### Négatives

- Deux fournisseurs interviennent dans le courriel du domaine.
- Les adresses des destinataires et les messages passent par un service situé aux États-Unis : la politique de confidentialité doit le mentionner.
- L'adresse `confidentialite@meeplezone.com`, affichée dans les pages de confidentialité et de conditions, doit être remplacée par celle en `.ca`.
- Les réponses montrent l'adresse de la boîte Gmail et non celle du domaine.
- Les messages reçus passent par Cloudflare et Google : la politique de confidentialité doit aussi le mentionner.
- Les enregistrements DNS du domaine principal changent : ajout des enregistrements MX et remplacement de l'enregistrement SPF qui interdit tout envoi.
- La boîte doit être consultée : le délai de réponse annoncé pour les renseignements personnels en dépend.
- Le plafond de 100 courriels par jour est commun à tout le site : les limites de l'[ADR 0017](0017-verification-du-courriel.md), par compte et par adresse, n'empêchent pas plusieurs comptes de l'épuiser.
- Un changement des conditions de l'offre gratuite peut obliger à payer ou à changer de fournisseur.
