# ADR 0019 : Photo de profil : traitement, visibilité et mise en cache

- **Statut :** accepté
- **Date :** 2026-11-30

## Contexte

Chaque personne pourra téléverser sa photo de profil, la remplacer et la retirer ([issue 214](https://github.com/jeison-souza/MeepleZone/issues/214)). Le [schéma de données](../schema/schema-donnees.md) prévoit déjà de la conserver dans la table `annexe`. Il reste à fixer ce qui est accepté et conservé, et qui peut voir la photo. Le choix de la bibliothèque de traitement des images fait l'objet de l'[ADR 0020](0020-bibliotheque-de-traitement-des-images.md).

La photo est un renseignement personnel. Le fichier vient de l'extérieur : il peut être très lourd, très grand une fois décodé, ou porter des métadonnées comme la position géographique. Jusqu'ici, la personne qui envoie une demande d'amitié ne voyait que ce qu'elle avait saisi, jamais le nom ni la photo du compte visé. Pour une demande faite avec un code d'amitié, cette discrétion l'empêche de vérifier qu'elle a écrit à la bonne personne.

## Options considérées

### Image conservée

| Option | Avantages | Inconvénients |
|---|---|---|
| A. Le fichier reçu, tel quel | Aucune perte; recadrage possible plus tard | Fichiers lourds dans la base; métadonnées conservées; contenu non vérifié servi à d'autres personnes |
| B. Une seule image réencodée, de petite taille | Base légère; métadonnées retirées; seul un contenu produit par l'application est servi | L'original est perdu : changer le cadrage demande un nouvel envoi |

### Recadrage

| Option | Avantages | Inconvénients |
|---|---|---|
| C. Automatique, au centre | Aucune étape de plus pour la personne; peu de code | Un sujet décentré peut être coupé |
| D. Choisi à l'écran | La personne contrôle le résultat | Beaucoup plus de code dans l'interface |

### Visibilité

| Option | Avantages | Inconvénients |
|---|---|---|
| E. Toute personne connectée qui connaît l'identifiant de l'image | Aucune règle à vérifier | Un identifiant difficile à deviner n'est pas une autorisation; une adresse transmise reste utilisable par n'importe quel compte |
| F. Les amis et la personne qui reçoit une demande | Même règle que pour le nom jusqu'ici | La personne qui demande par code ne peut pas vérifier à qui elle a écrit |
| G. L'option F, plus la personne qui a demandé avec le code d'amitié | Le code est donné volontairement et la demande peut être vérifiée | Toute personne qui obtient le code voit le nom et la photo sans consentement |

### Mise en cache par le navigateur

| Option | Avantages | Inconvénients |
|---|---|---|
| H. Longue, puisque l'image ne change jamais | Presque aucune requête répétée | La fin d'une amitié n'aurait pas d'effet avant longtemps |
| I. Privée, pendant un jour | Peu de requêtes; les droits sont revérifiés rapidement | Une image reste visible jusqu'à un jour après la perte du droit |

## Décision

**Envoi.** Les formats acceptés sont JPEG, PNG et WebP, reconnus à partir du contenu. La taille maximale est de 5 Mo. Les dimensions sont lues avant le décodage, et une image de plus de 40 mégapixels est refusée. Pour une image animée, seule la première vue est utilisée.

**Image conservée : option B.** L'image est orientée correctement, réencodée en WebP de 256 × 256 pixels, sans métadonnées, et enregistrée en binaire dans `annexe.contenu`. Le fichier reçu n'est pas conservé. Le nom du fichier est produit par l'application.

**Recadrage : option C.** Un recadrage choisi à l'écran ne sera envisagé que si le résultat est insatisfaisant. L'image est conservée carrée et affichée en rond.

**Visibilité : option G.** La photo d'une personne est visible par :

- elle-même;
- ses amis;
- la personne à qui elle a envoyé une demande d'amitié, tant que cette demande figure dans ses demandes reçues;
- la personne qui lui a envoyé une demande **avec son code d'amitié**, tant que cette demande s'affiche « en attente » (états `en_attente` et `ignoree`). Cette personne voit aussi le nom. Une demande rejetée ne montre plus ni l'un ni l'autre.

Une demande faite avec un courriel ne montre jamais le nom ni la photo avant l'acceptation, même rattachée à un compte : sinon, elle révélerait que l'adresse appartient à un compte ([ADR 0004](0004-liaison-comptes-fournisseurs.md)). Le critère est donc la présence de `code_destinataire`, et non celle de `destinataire_id`.

La règle est vérifiée par la logique d'affaires ([ADR 0008](0008-logique-d-affaires-testable.md)). Une image inexistante et une image interdite donnent la même réponse. Seules les annexes qui sont la photo d'une personne peuvent être lues de cette façon.

**Mise en cache : option I.**

## Conséquences

### Positives

- La base reste légère et aucune métadonnée du fichier d'origine n'est conservée ni diffusée.
- La personne qui demande avec un code peut vérifier qu'elle a écrit à la bonne personne.
- La table `annexe` et la colonne `utilisateur.photo_id` suffisent : aucune migration n'est nécessaire.

### Négatives

- Quiconque obtient le code d'amitié d'une personne peut voir son nom et sa photo. Changer de code ne les retire pas des demandes déjà envoyées.
- Ignorer une demande faite par code ne cache rien, même une photo changée par la suite. Seul le rejet les cache, et la personne qui demande le voit alors.
- Quand une demande par code existe, une demande par courriel vers la même personne ne crée pas de seconde ligne : la personne qui demande peut en déduire que l'adresse appartient au compte nommé.
- Ce qui a déjà été vu ne peut pas être repris, et le navigateur peut conserver une image jusqu'à un jour.
- La politique de confidentialité et la foire aux questions doivent dire qui voit le nom et la photo.
- L'[ADR 0012](0012-identite-dans-la-session.md), qui indiquait que la photo n'est pas conservée, est amendé.
