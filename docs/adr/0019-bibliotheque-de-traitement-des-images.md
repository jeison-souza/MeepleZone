# ADR 0019 : Bibliothèque de traitement des images

- **Statut :** accepté
- **Date :** 2026-11-30

## Contexte

Les personnes pourront téléverser leur photo de profil, la remplacer et la retirer ([issue 214](https://github.com/jeison-souza/MeepleZone/issues/214)). Le [schéma de données](../schema/schema-donnees.md) prévoit que l'image est redimensionnée et réencodée avant d'être conservée : le fichier reçu n'est jamais enregistré tel quel.

.NET ne fournit pas, pour une application serveur sous Linux, de quoi décoder, redimensionner et réencoder des images : une bibliothèque est nécessaire. Elle traite des fichiers fournis par les personnes utilisatrices et touche donc à la sécurité. Les critères retenus sont la licence, l'entretien, le fonctionnement dans une image Docker Linux, les avis de sécurité, la taille et la quantité de code à écrire.

## Options considérées

| Option | Avantages | Inconvénients |
|---|---|---|
| A. SkiaSharp (bibliothèque Skia de Google, native) | Licence MIT; maintenue par Microsoft et le projet .NET; très utilisée; aucun avis de sécurité publié dans son dépôt | Opérations de base seulement : l'orientation de la photo et le recadrage sont à écrire; paquet supplémentaire pour Linux; environ 75 Mo de paquets |
| B. NetVips (bibliothèque libvips, native) | Rapide et économe en mémoire; création de miniatures prévue; paquets légers; licence MIT pour la partie .NET | Binaires natifs sous licence LGPL; paquet maintenu par une seule personne; communauté plus petite; 9 avis de sécurité pour libvips en douze mois, dont 3 de gravité élevée |
| C. Magick.NET (bibliothèque ImageMagick, native) | Très complète; licence Apache 2.0; peu de code à écrire | Bien plus large que le besoin, donc une surface d'attaque plus grande, à restreindre par la configuration; environ 97 Mo; environ 300 avis de sécurité en douze mois pour ImageMagick (estimation), la plupart de gravité faible ou modérée |
| D. ImageSharp (entièrement en C#) | Aucun binaire natif; légère; très utilisée | *Six Labors Split License* : depuis la version 4, une clé est exigée à la compilation, gratuite sur demande pour un projet à code source ouvert, à ajouter à l'intégration continue et à la construction de l'image Docker; la branche 3 reçoit des correctifs de sécurité jusqu'au 12 mai 2027; 14 avis de sécurité en douze mois, dont 10 de gravité élevée |

Les versions, les licences et les avis de sécurité ont été consultés le 30 novembre 2026 et peuvent changer. Le nombre d'avis dépend aussi de la manière dont chaque projet les publie : il ne mesure pas à lui seul la sécurité d'une bibliothèque.

## Décision

**Option A : SkiaSharp.** Sa licence n'impose ni clé ni condition particulière, son entretien est assuré par un éditeur établi et le code supplémentaire reste limité pour des photos de profil.

- La bibliothèque n'est utilisée que dans l'adaptateur `Systeme/Images`, derrière une interface de `Systeme/Interfaces` ([ADR 0009](0009-organisation-de-la-solution.md)). La logique d'affaires et le site ne la connaissent pas ([ADR 0008](0008-logique-d-affaires-testable.md)).
- Sous Linux, le paquet `SkiaSharp.NativeAssets.Linux.NoDependencies` est employé : l'application ne dessine pas de texte et n'a donc pas besoin de polices dans l'image Docker.
- Le contenu reçu est toujours décodé puis réencodé. Le format est reconnu à partir du contenu, et non du nom du fichier ou du type annoncé par le navigateur.
- L'image conservée est orientée correctement et ne contient aucune métadonnée du fichier d'origine, en particulier la position géographique.
- Des tests automatisés doivent démontrer l'orientation et le retrait des métadonnées, et un essai doit confirmer le fonctionnement dans le conteneur Linux. En cas d'échec, la décision est revue, en commençant par l'option B.

Les formats acceptés, les limites de taille, le recadrage, la visibilité de la photo et sa mise en cache ne sont pas couverts par cet ADR et restent à décider.

## Conséquences

### Positives

- Aucune clé ni aucun coût de licence.
- La bibliothèque se remplace en changeant l'adaptateur seulement.
- Le même adaptateur pourra servir aux autres images, comme les couvertures de jeux.

### Négatives

- L'orientation, le recadrage et le redimensionnement demandent du code et des tests propres au projet.
- Une bibliothèque native s'ajoute à l'image Docker, qui grossit.
- Skia, écrite en C++, décode des fichiers venant de l'extérieur : les mises à jour du paquet doivent être suivies, et la taille des images doit être bornée avant le décodage.
- La mise en œuvre de la photo de profil demandera d'amender l'[ADR 0012](0012-identite-dans-la-session.md), qui indique que la photo n'est pas conservée.
