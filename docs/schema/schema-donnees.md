# Schéma de données de MeepleZone

| | |
|---|---|
| **Version** | 0.16 ([historique des versions](#historique-des-versions)) |
| **Date** | 30 novembre 2026 |
| **Statut** | Complet pour le produit minimal viable; sujet à révision après la mise en œuvre de l'authentification par les fournisseurs d'identité et les premiers tests contre une base de données réelle |
| **Portée** | Comptes, annexes, catalogue de jeux, collection et amitiés |

Ce document décrit les tables de la base de données, leurs champs et leurs relations. Il réunit en un seul schéma les quatre blocs du produit minimal viable : les comptes et les annexes, le catalogue de jeux, la collection de chaque utilisateur et les amitiés.

Le système retenu est PostgreSQL (voir l'[ADR 0005](../adr/0005-base-de-donnees.md)). L'authentification passe uniquement par des fournisseurs externes, sans mot de passe local (voir l'[ADR 0001](../adr/0001-authentification.md)), et la liaison de plusieurs fournisseurs à un même compte suit l'[ADR 0004](../adr/0004-liaison-comptes-fournisseurs.md).

Le script SQL généré par les migrations d'EF Core se trouve dans [`schema.sql`](schema.sql). Il crée les onze tables décrites ici, dans l'ordre des migrations. Il contient aussi les données initiales des modes de jeu, des mécaniques et des comptes techniques. Il est généré à nouveau à chaque migration, à partir de `code source/MeepleZone` : `dotnet ef migrations script --project Systeme/Donnees --output ../../docs/schema/schema.sql`. Sa version idempotente, [`schema-idempotent.sql`](schema-idempotent.sql), vérifie `historique_migration` avant chaque migration : elle s'applique à une base dans n'importe quel état, et se régénère de la même façon avec `--idempotent` et `--output ../../docs/schema/schema-idempotent.sql`. L'application applique elle-même les migrations à son démarrage; ces scripts servent à la révision et, au besoin, à une application manuelle (voir l'[ADR 0007](../adr/0007-strategie-de-migrations.md)).

## Contenu

1. [Conventions](#conventions) et [lecture des tableaux de colonnes](#lecture-des-tableaux-de-colonnes)
2. [Vue d'ensemble](#vue-densemble)
3. [Comptes et annexes](#comptes-et-annexes) : `utilisateur`, `identite_externe`, `annexe`, `demande_verification`
4. [Catalogue de jeux](#catalogue-de-jeux) : `jeu`, `mode_jeu`, `mecanique`, `jeu_mecanique`
5. [Collection](#collection) : `possession`
6. [Amitiés](#amitiés) : `demande_amitie`, `amitie`
7. [Reste à décider](#reste-à-décider)
8. [Historique des versions](#historique-des-versions)

## Conventions

- Les noms de tables et de colonnes sont en français, en `snake_case` minuscule, sans accent mais en conservant la lettre (« Crée le » devient `cree_le`), au singulier et sans article. Dans le code C#, les propriétés restent en PascalCase (`CreeLe`) : la conversion est automatique.
- Les clés primaires s'appellent `id` et sont des `uuid`. Les clés étrangères se nomment `<table>_id` (par exemple `utilisateur_id`). Quand il faut préciser la fonction de la ligne référencée dans la relation, ce nom de fonction remplace le nom de la table : `cree_par_id` (l'utilisateur qui a créé) et `demandeur_id` (l'utilisateur qui fait la demande).
- Les dates et heures sont stockées en UTC (type `timestamptz`). Les colonnes d'horodatage se terminent par `_le`. `cree_le` est rempli par la base de données (valeur par défaut `DEFAULT now()`); `modifie_le` reçoit la même valeur par défaut à l'insertion, puis l'application le met à jour à chaque modification (aucun déclencheur dans la base). `modifie_le` n'existe que dans les tables dont les lignes changent.
- Les colonnes de texte comparées sans égard à la casse (le courriel) utilisent une collation non déterministe (ICU), car la comparaison de texte de PostgreSQL est sensible à la casse par défaut.
- Les valeurs qui forment une courte liste fixe (rôle, statut) sont des textes limités par une contrainte `CHECK`.

### Lecture des tableaux de colonnes

Chaque table est décrite par un tableau à quatre colonnes : le nom de la colonne, son type PostgreSQL, ses contraintes et sa description. La colonne « Contraintes » utilise les termes de PostgreSQL :

| Terme | Sens |
|---|---|
| `PRIMARY KEY` | Identifie la ligne de façon unique (implique `NOT NULL` et `UNIQUE`). |
| `NOT NULL` | La valeur est obligatoire. Sans cette mention, la colonne peut être vide. |
| `UNIQUE` | Aucune valeur ne peut se répéter dans la table. |
| `REFERENCES table(colonne)` | Clé étrangère : la valeur doit exister dans l'autre table. |
| `ON DELETE SET NULL` | Si la ligne référencée est supprimée, la colonne devient vide. |
| `ON DELETE CASCADE` | Si la ligne référencée est supprimée, cette ligne l'est aussi. |
| `ON DELETE RESTRICT` | La ligne référencée ne peut pas être supprimée tant qu'elle est utilisée. |
| `CHECK (...)` | Condition que la valeur doit respecter. |
| `DEFAULT ...` | Valeur utilisée quand aucune n'est fournie. |
| `¹` | Contrainte aussi vérifiée dans le code (voir ci-dessous). |

¹ Une contrainte marquée de ce signe est aussi vérifiée dans le code du domaine, et un test automatique en confirme la règle. La base de données reste la dernière protection (une erreur de code, une modification manuelle), mais la règle est d'abord exprimée dans le code, où elle se lit et se teste sans base réelle. Les contraintes non marquées (clés étrangères, unicité) ne sont garanties que par la base; le code n'en gère que l'erreur.

## Vue d'ensemble

```mermaid
erDiagram
    utilisateur ||--o{ identite_externe : "possede"
    annexe |o--o| utilisateur : "est la photo de"
    utilisateur |o--o{ annexe : "cree"
    utilisateur |o--o{ jeu : "cree"
    annexe |o--o| jeu : "est la couverture de"
    mode_jeu |o--o{ jeu : "classe"
    jeu ||--o{ jeu_mecanique : "a"
    mecanique ||--o{ jeu_mecanique : "qualifie"
    utilisateur ||--o{ possession : "possede"
    jeu ||--o{ possession : "est possede par"
    utilisateur ||--o{ demande_amitie : "envoie"
    utilisateur |o--o{ demande_amitie : "recoit"
    utilisateur ||--o{ amitie : "est ami (a)"
    utilisateur ||--o{ amitie : "est ami (b)"
    utilisateur ||--o{ demande_verification : "demande"
```

Le diagramme ne montre que les relations. Les colonnes de chaque table figurent dans le diagramme de sa section.

## Comptes et annexes

```mermaid
erDiagram
    utilisateur ||--o{ identite_externe : "possede"
    annexe |o--o| utilisateur : "est la photo de"
    utilisateur |o--o{ annexe : "cree"
    utilisateur ||--o{ demande_verification : "demande"

    utilisateur {
        uuid id PK
        text courriel "nullable, collation ICU, unique si vérifié"
        timestamptz courriel_verifie_le "nullable"
        text nom_affichage
        text role "membre, administrateur, systeme"
        uuid photo_id FK "nullable"
        text code_amitie UK
        text visibilite_collection "privee, amis"
        timestamptz cree_le
        timestamptz modifie_le
    }

    identite_externe {
        uuid id PK
        uuid utilisateur_id FK
        text fournisseur "Google, Microsoft"
        text identifiant_compte_externe "sub chez Google, id de l'utilisateur chez Microsoft"
        text courriel "nullable, collation ICU"
        timestamptz derniere_connexion_le
        timestamptz cree_le
        timestamptz modifie_le
    }

    annexe {
        uuid id PK
        text nom_fichier
        bytea contenu
        text type_mime
        int taille_octets
        uuid cree_par_id FK
        timestamptz cree_le
    }

    demande_verification {
        uuid id PK
        uuid utilisateur_id FK
        text courriel "collation ICU"
        timestamptz cree_le
        timestamptz envoye_le "nullable"
        interval duree_validite
    }
```

### Table `utilisateur`

Représente une personne dans MeepleZone, indépendamment du fournisseur qu'elle utilise pour se connecter. Les collections et les amitiés se rattachent à cette table, jamais à un fournisseur. Une personne qui se connecte tantôt avec Google, tantôt avec Microsoft reste donc le même utilisateur.

| Colonne | Type | Contraintes | Description |
|---|---|---|---|
| `id` | `uuid` | `PRIMARY KEY` | Identifiant de l'utilisateur. |
| `courriel` | `text` (collation ICU) | unique parmi les courriels vérifiés, `CHECK (courriel = btrim(courriel) AND courriel <> '')`¹ | Courriel du compte, **facultatif** : celui que MeepleZone utilise pour joindre la personne et pour la retrouver par courriel (recherche d'amis). Copié de la première connexion externe quand le fournisseur en communique un, il appartient ensuite à la personne, qui pourra le changer ou, s'il manquait, l'ajouter ([ADR 0016](../adr/0016-ajout-et-modification-du-courriel.md)). Vide pour une personne dont le fournisseur n'en donne pas : la connexion et le code d'amitié fonctionnent sans lui. Un courriel vérifié est unique dans toute la table, sans égard à la casse; un courriel non vérifié ne réserve pas l'adresse (ADR 0004, règle 1), et plusieurs comptes sans courriel sont permis. Un courriel saisi par la personne est enregistré dès la saisie, sans date de vérification, sauf si un autre compte l'a déjà vérifié (ADR 0016). La vérification d'un courriel le retire des autres comptes qui l'ont sans l'avoir vérifié (ADR 0017). Un texte vide, fait seulement d'espaces, ou avec des espaces au début ou à la fin n'est pas accepté par la base : le code retire ces espaces avant d'enregistrer et traite un texte vide comme une absence. |
| `courriel_verifie_le` | `timestamptz` | | Moment où le courriel du compte a été vérifié (UTC), uniquement par un lien envoyé par MeepleZone ([ADR 0017](../adr/0017-verification-du-courriel.md)). Vide tant qu'il ne l'est pas (et toujours vide sans courriel), et effacé quand le courriel change. La connexion ne dépend pas de cette valeur : elle autorise les communications par courriel et la réception des demandes d'amitié faites par courriel. |
| `nom_affichage` | `text` | `NOT NULL` | Nom montré aux autres utilisateurs. Copié du fournisseur lors de la première connexion, puis modifiable par la personne : une reconnexion ne le remplace pas. Seul le code valide ce nom (sans espaces au début ni à la fin, non vide, au plus 50 éléments de texte); la base n'impose que `NOT NULL`, donc aucune migration. Il n'est copié nulle part : les amitiés et la collection d'un ami le lisent dans cette colonne. Le compte technique « Système » ne se renomme pas. |
| `role` | `text` | `NOT NULL`, `DEFAULT 'membre'`, `CHECK (role IN ('membre', 'administrateur', 'systeme'))`¹ | Ce que la personne peut faire dans MeepleZone (voir ci-dessous). |
| `photo_id` | `uuid` | `REFERENCES annexe(id) ON DELETE SET NULL` | Photo de profil. Vide tant qu'aucune photo n'est enregistrée. |
| `code_amitie` | `text` | `NOT NULL`, `UNIQUE`, `CHECK (code_amitie ~ '^[A-HJ-NP-Z2-9]{8}$')`¹ | Code que la personne peut donner pour qu'on lui demande son amitié (voir la section sur les amitiés). |
| `visibilite_collection` | `text` | `NOT NULL`, `DEFAULT 'privee'`, `CHECK (visibilite_collection IN ('privee', 'amis'))`¹ | Qui peut voir la collection : `privee` (la personne seule) ou `amis` (la personne et ses amis acceptés). Une nouvelle personne commence à `privee`. |
| `cree_le` | `timestamptz` | `NOT NULL`, `DEFAULT now()` | Moment de création du compte (UTC). |
| `modifie_le` | `timestamptz` | `NOT NULL`, `DEFAULT now()` | Moment de la dernière modification (UTC), mis à jour par l'application. |

Rôles :

- `membre` : l'utilisateur ordinaire, valeur par défaut.
- `administrateur` : peut aussi faire ce que fait un membre, plus les actions d'administration (par exemple valider un jeu créé par quelqu'un d'autre).
- `systeme` : compte technique qui ne se connecte jamais, utilisé pour les actions automatiques. Il n'a aucune connexion externe (`identite_externe`) et son courriel est une adresse réservée qui ne reçoit rien (aucune boîte n'existe à cette adresse); ces exceptions aux règles des connexions sont appliquées par le code. Il est créé par les données initiales.
- Un seul rôle par utilisateur. Si des rôles qui s'additionnent deviennent nécessaires (par exemple modérateur et administrateur), la colonne sera remplacée par une table de rôles.
- Le rôle ne se modifie jamais à partir d'une saisie de l'utilisateur. Le premier administrateur est promu par une mise à jour manuelle dans la base de données, après sa première connexion.

Les données initiales créent deux comptes techniques, avec des identifiants fixes de version 7, la visibilité de collection `privee` et un code d'amitié fictif qui respecte le format du champ :

| Compte | Courriel | Code d'amitié |
|---|---|---|
| Système | `systeme@meeplezone.ca` | `SYSTEME2` |
| Utilisateur supprimé | `utilisateur-supprime@meeplezone.ca` | `EFFACE22` |

Ces comptes ne se connectent pas, n'ont pas d'amis et ne sont jamais supprimés par le parcours de suppression de compte; ces règles sont appliquées par le code.

Quand une personne supprime son compte, sa ligne est supprimée et ses données personnelles disparaissent avec elle. Le contenu partagé qu'elle a créé (jeux, couvertures) est conservé et rattaché au compte technique « Utilisateur supprimé » (voir l'[ADR 0006](../adr/0006-suppression-de-compte.md)).

### Table `identite_externe`

Chaque ligne est une façon de se connecter : un fournisseur et l'identifiant que ce fournisseur donne à la personne. Elle permet de rattacher plusieurs fournisseurs à un même utilisateur (ADR 0004, option B : liaison explicite).

| Colonne | Type | Contraintes | Description |
|---|---|---|---|
| `id` | `uuid` | `PRIMARY KEY` | Identifiant de la connexion. |
| `utilisateur_id` | `uuid` | `NOT NULL`, `REFERENCES utilisateur(id) ON DELETE CASCADE` | Utilisateur auquel appartient cette connexion. |
| `fournisseur` | `text` | `NOT NULL` | Nom du fournisseur (`Google`, `Microsoft`). Un texte plutôt qu'une table de référence : l'ajout d'un fournisseur (ADR 0001) ne demande pas de modification du schéma. |
| `identifiant_compte_externe` | `text` | `NOT NULL` | Identifiant stable du compte de la personne chez le fournisseur : le `sub` chez Google, le `id` de l'utilisateur chez Microsoft. Contrairement au courriel, il ne change pas. |
| `courriel` | `text` (collation ICU) | | Courriel communiqué par ce fournisseur, s'il en communique un, conservé à titre d'information (il aide le soutien à retrouver un compte). Il se met à jour quand il change chez le fournisseur, sans effet sur le courriel du compte. Vide quand le fournisseur n'en donne pas. |
| `derniere_connexion_le` | `timestamptz` | `NOT NULL`, `DEFAULT now()` | Dernière fois que la personne s'est connectée avec ce fournisseur (UTC). Écrite à la connexion, pas à chaque requête. |
| `cree_le` | `timestamptz` | `NOT NULL`, `DEFAULT now()` | Moment où la connexion a été associée au compte (UTC). |
| `modifie_le` | `timestamptz` | `NOT NULL`, `DEFAULT now()` | Moment de la dernière modification (UTC), mis à jour par l'application. Une simple connexion (`derniere_connexion_le`) ne compte pas comme une modification. |

Contraintes sur la table : `UNIQUE (fournisseur, identifiant_compte_externe)` et `CHECK (courriel = btrim(courriel) AND courriel <> '')` : un courriel vide, fait d'espaces ou avec des espaces aux extrémités est refusé (l'absence de courriel s'écrit `NULL`). Un index non unique, `ix_identite_externe_courriel`, porte sur `courriel` : il sert à retrouver les connexions qui ont un courriel donné quand l'application cherche un compte probable à la première connexion d'une personne (ADR 0004, règle 1).

Règles :

- Le couple (`fournisseur`, `identifiant_compte_externe`) est unique : une même connexion externe ne peut appartenir qu'à un seul utilisateur (ADR 0004, règle 2).
- Un utilisateur possède une ou plusieurs connexions externes (relation un à plusieurs). La dernière connexion d'un compte ne peut pas être retirée; cette règle est appliquée par le code et non par la base : le dépôt compte les connexions et supprime celle qui est demandée dans une transaction sérialisable, de sorte que deux retraits simultanés ne peuvent pas laisser un compte sans connexion (le second est refusé, la personne peut réessayer). Une connexion retirée disparaît; le même compte externe peut ensuite être lié de nouveau, à ce compte ou à un autre. Le retrait ne change ni le courriel du compte ni sa photo.
- Le courriel n'est pas unique dans cette table : une même personne peut avoir le même courriel chez deux fournisseurs. Entre comptes différents, seul un courriel de compte vérifié est unique.
- À la création du compte, `utilisateur.courriel` est celui de la première connexion quand le fournisseur en communique un; sinon il reste vide et le compte est créé quand même (ADR 0004, règle 5). Ensuite il peut différer de ceux des connexions, car la personne peut changer le sien et les fournisseurs peuvent changer le leur.
- Le dernier accès d'une personne, et le fournisseur utilisé, se lisent dans la connexion dont `derniere_connexion_le` est la plus récente. Aucune adresse IP ni information sur le navigateur n'est conservée.
- Les connexions n'appartiennent qu'à l'utilisateur et aucune autre table n'en dépend : la suppression en cascade (`ON DELETE CASCADE`) est sûre ici. Le comportement des autres clés étrangères vers `utilisateur` est fixé par l'[ADR 0006](../adr/0006-suppression-de-compte.md) : `CASCADE` pour les données personnelles, `RESTRICT` pour `cree_par_id`.

### Table `annexe`

Conserve un fichier téléversé (pour l'instant des images) dans la base de données, plutôt qu'un simple lien. Les adresses d'images des fournisseurs peuvent expirer ou changer, et les jeux créés par les utilisateurs ont besoin d'une couverture : une table générique sert aux deux, et à d'autres usages futurs. Elle est distincte des tables qui l'utilisent, ce qui évite de charger l'image à chaque lecture d'un utilisateur ou d'un jeu.

| Colonne | Type | Contraintes | Description |
|---|---|---|---|
| `id` | `uuid` | `PRIMARY KEY` | Identifiant de l'annexe. |
| `nom_fichier` | `text` | `NOT NULL`, `CHECK (char_length(nom_fichier) BETWEEN 1 AND 255)`¹ | Nom du fichier tel qu'il sera affiché ou proposé au téléchargement. Pour une photo de profil, un nom produit par l'application (`photo-profil.webp`). |
| `contenu` | `bytea` | `NOT NULL` | Le fichier, ici une image redimensionnée et réencodée. |
| `type_mime` | `text` | `NOT NULL` | Format du fichier (`image/webp`, `image/jpeg`). |
| `taille_octets` | `integer` | `NOT NULL`, `CHECK (taille_octets > 0)`¹ | Taille du contenu, pour la limiter et la vérifier. |
| `cree_par_id` | `uuid` | `NOT NULL`, `REFERENCES utilisateur(id) ON DELETE RESTRICT` | Utilisateur qui a téléversé le fichier (créé par). À la suppression de son compte, le code le remplace par le compte technique « Utilisateur supprimé »; la photo de profil, elle, est supprimée avec le compte. |
| `cree_le` | `timestamptz` | `NOT NULL`, `DEFAULT now()` | Moment du téléversement (UTC). Pas de `modifie_le` : une annexe ne change pas. |

Règles :

- Les références vont de la table qui utilise l'annexe vers l'annexe : `utilisateur.photo_id` et `jeu.couverture_id`. L'annexe ne connaît pas son utilisateur, ce qui évite une association polymorphe sans clé étrangère.
- Une annexe est immuable : pour changer une photo, une nouvelle annexe est créée, la référence est mise à jour et l'ancienne est supprimée. L'identifiant suffit alors à mettre l'image en cache; pour une photo de profil, ce cache est privé et d'une durée d'un jour, pour que les droits soient revérifiés ([ADR 0019](../adr/0019-photo-de-profil.md)).
- « Qui l'a créée » (`cree_par_id`) est distinct de « qui l'utilise » : la couverture d'un jeu reste en place si la personne qui l'a téléversée supprime son compte.
- Le nom du fichier est une donnée fournie par l'utilisateur : il est nettoyé avant d'être enregistré (sans chemin ni caractères de contrôle) et ne sert jamais à construire un chemin sur un disque. Comme l'image est réencodée, son extension correspond au `type_mime` conservé.
- La photo de profil est téléversée par la personne : un fichier JPEG, PNG ou WebP d'au plus 5 Mo et 40 mégapixels. Elle est recadrée au centre et conservée en WebP de 256 × 256 pixels, sans métadonnées; le fichier reçu n'est pas conservé ([ADR 0019](../adr/0019-photo-de-profil.md)). La reprise de la photo du fournisseur est envisagée pour plus tard.
- La photo est facultative : sans photo, l'interface affiche un avatar avec les initiales. La personne peut la remplacer ou la retirer.
- La photo n'est visible que par la personne, ses amis, la personne à qui elle a envoyé une demande d'amitié encore dans ses demandes reçues, et la personne qui lui a envoyé une demande par code d'amitié encore affichée « en attente » (voir [`demande_amitie`](#table-demande_amitie)).
- La photo est un renseignement personnel : elle est supprimée avec le compte (ADR 0006).

### Table `demande_verification`

Chaque ligne est une demande de vérification d'un courriel ([ADR 0017](../adr/0017-verification-du-courriel.md)). Le lien envoyé ne contient que l'identifiant de la demande, chiffré et signé. La table porte l'échéance et sert aussi aux limites d'envoi et au suivi des envois.

| Colonne | Type | Contraintes | Description |
|---|---|---|---|
| `id` | `uuid` | `PRIMARY KEY` | Identifiant de la demande. |
| `utilisateur_id` | `uuid` | `NOT NULL`, `REFERENCES utilisateur(id) ON DELETE CASCADE` | Compte qui fait la demande. |
| `courriel` | `text` (collation ICU) | `NOT NULL`, `CHECK (courriel = btrim(courriel) AND courriel <> '')`¹ | Adresse à vérifier. |
| `cree_le` | `timestamptz` | `NOT NULL`, `DEFAULT now()` | Moment de la demande (UTC), point de départ de la durée de validité. |
| `envoye_le` | `timestamptz` | | Moment de l'envoi du courriel (UTC). Vide tant que l'envoi n'a pas réussi. |
| `duree_validite` | `interval` | `NOT NULL`, `CHECK (duree_validite > interval '0')`¹ | Durée de validité appliquée à cette demande. |

Deux index non uniques, sur `utilisateur_id` et sur `courriel`, servent aux limites d'envoi.

Règles :

- Les limites d'envoi comptent les demandes par compte (`utilisateur_id`) et par adresse (`courriel`), même celles dont l'envoi a échoué. Elles sont appliquées par le code, selon l'ADR 0017.
- La confirmation est acceptée si la demande appartient au compte connecté, porte sur le courriel actuel du compte et n'est pas échue (`cree_le` plus `duree_validite`). Cette règle est appliquée par le code.
- Une nouvelle demande n'annule pas les précédentes.
- Les demandes de plus de 24 heures qui sont échues sont supprimées lors d'une demande suivante.
- Pas de `modifie_le` : le seul changement d'une ligne est daté par `envoye_le`.

## Catalogue de jeux

Le catalogue est partagé par tous les utilisateurs et ne contient que des **faits** sur les jeux. Ce qui est personnel (la possession d'un jeu, une note, un commentaire) appartient à la collection de chaque personne, décrite dans la section suivante.

```mermaid
erDiagram
    mode_jeu |o--o{ jeu : "classe"
    jeu ||--o{ jeu_mecanique : "a"
    mecanique ||--o{ jeu_mecanique : "qualifie"

    jeu {
        uuid id PK
        text nom
        smallint annee_publication
        smallint joueurs_min
        smallint joueurs_max
        smallint joueurs_meilleur "nullable"
        smallint duree_min_minutes
        smallint duree_max_minutes
        smallint age_min
        numeric complexite "1 à 5"
        uuid mode_jeu_id FK "nullable"
        text editeur
        int bgg_id UK "nullable"
        uuid couverture_id FK "nullable"
        text couverture_url "nullable"
        text statut "en_attente, valide, refuse"
        uuid cree_par_id FK
        timestamptz cree_le
        timestamptz modifie_le
    }

    mode_jeu {
        uuid id PK
        text nom UK
        text description "nullable"
        timestamptz cree_le
    }

    mecanique {
        uuid id PK
        text nom UK
        text description "nullable"
        int bgg_id UK "nullable"
        timestamptz cree_le
    }

    jeu_mecanique {
        uuid jeu_id PK, FK
        uuid mecanique_id PK, FK
    }
```

### Table `jeu`

Un jeu de société du catalogue. Chaque jeu y existe **une seule fois** : plusieurs utilisateurs peuvent le posséder sans que ses caractéristiques soient copiées. Un jeu provient soit de BoardGameGeek, soit d'un utilisateur qui l'a créé à la main quand il est absent des deux.

| Colonne | Type | Contraintes | Description |
|---|---|---|---|
| `id` | `uuid` | `PRIMARY KEY` | Identifiant du jeu. |
| `nom` | `text` | `NOT NULL`, `CHECK (char_length(nom) BETWEEN 1 AND 255)`¹ | Nom du jeu. C'est le seul champ que la personne doit remplir : un jeu créé à la main peut être décrit en peu de mots. Les autres colonnes obligatoires (`statut`, `cree_par_id`, dates) sont remplies par l'application ou par la base de données. Plusieurs jeux peuvent porter le même nom. |
| `nom_recherche` | `text` | `NOT NULL`, colonne calculée stockée : `lower(unaccent_immuable(nom))`, index de trigrammes (`gin_trgm_ops`) | Nom en minuscules et sans accents, calculé par la base de données et jamais écrit par l'application. Il sert à la recherche et à la détection des doublons (voir l'[ADR 0015](../adr/0015-recherche-sans-accents.md)). |
| `annee_publication` | `smallint` | | Année de publication. |
| `joueurs_min` | `smallint` | `CHECK (joueurs_min >= 1)`¹ | Nombre minimal de joueurs. |
| `joueurs_max` | `smallint` | `CHECK (joueurs_max >= 1)`¹ | Nombre maximal de joueurs. |
| `joueurs_meilleur` | `smallint` | `CHECK (joueurs_meilleur >= 1)`¹ | Nombre de joueurs avec lequel le jeu est le plus apprécié (le « meilleur » nombre de joueurs). Une seule valeur, comprise entre le minimum et le maximum quand ils sont connus. |
| `duree_min_minutes` | `smallint` | `CHECK (duree_min_minutes > 0)`¹ | Durée minimale d'une partie, en minutes. |
| `duree_max_minutes` | `smallint` | `CHECK (duree_max_minutes > 0)`¹ | Durée maximale d'une partie, en minutes. |
| `age_min` | `smallint` | `CHECK (age_min >= 0)`¹ | Âge minimal recommandé. |
| `complexite` | `numeric(2,1)` | `CHECK (complexite BETWEEN 1 AND 5)`¹ | Complexité de 1 à 5, sur la même échelle que BoardGameGeek (le « poids »). Pour un jeu créé à la main, c'est le choix de la personne. |
| `mode_jeu_id` | `uuid` | `REFERENCES mode_jeu(id) ON DELETE RESTRICT` | Mode de jeu : qui joue contre qui (compétitif, coopératif, etc.). Peut être vide si le mode est inconnu. |
| `editeur` | `text` | | Éditeur, en texte simple. Avec l'année, il aide à distinguer des jeux qui portent le même nom. |
| `bgg_id` | `integer` | `UNIQUE` | Identifiant du jeu chez BoardGameGeek. Présent seulement pour un jeu importé. |
| `couverture_id` | `uuid` | `REFERENCES annexe(id) ON DELETE SET NULL` | Image de couverture téléversée par un utilisateur. |
| `couverture_url` | `text` | | Adresse de l'image de couverture chez BoardGameGeek. Seule l'adresse est conservée, jamais l'image. |
| `statut` | `text` | `NOT NULL`, `DEFAULT 'en_attente'`, `CHECK (statut IN ('en_attente', 'valide', 'refuse'))`¹ | État de validation du jeu (voir ci-dessous). |
| `cree_par_id` | `uuid` | `NOT NULL`, `REFERENCES utilisateur(id) ON DELETE RESTRICT` | Utilisateur qui a créé ou importé le jeu. À la suppression de son compte, le code le remplace par le compte technique « Utilisateur supprimé » (voir l'[ADR 0006](../adr/0006-suppression-de-compte.md)). |
| `cree_le` | `timestamptz` | `NOT NULL`, `DEFAULT now()` | Moment de la création (UTC). |
| `modifie_le` | `timestamptz` | `NOT NULL`, `DEFAULT now()` | Moment de la dernière modification (UTC), mis à jour par l'application. |

Contraintes sur la table :

- `CHECK (joueurs_min IS NULL OR joueurs_max IS NULL OR joueurs_min <= joueurs_max)`¹
- `CHECK (joueurs_meilleur IS NULL OR joueurs_min IS NULL OR joueurs_meilleur >= joueurs_min)`¹
- `CHECK (joueurs_meilleur IS NULL OR joueurs_max IS NULL OR joueurs_meilleur <= joueurs_max)`¹
- `CHECK (duree_min_minutes IS NULL OR duree_max_minutes IS NULL OR duree_min_minutes <= duree_max_minutes)`¹
- `CHECK (couverture_id IS NULL OR couverture_url IS NULL)`¹ : une couverture est un fichier téléversé ou une adresse externe, jamais les deux.

Règles :

- Le catalogue ne contient que des faits sur le jeu. Les informations personnelles (note, commentaire, possession) vont dans la collection de chaque utilisateur.
- **Origine du jeu :** un `bgg_id` présent signifie que le jeu vient de BoardGameGeek; sinon, il a été créé par un utilisateur. Aucune colonne `source` n'est ajoutée pour l'instant.
- **Données de BoardGameGeek :** seuls quelques détails de base sont conservés, sans modification, et seulement pour les jeux qu'un utilisateur ajoute (jamais la base complète), avec mention de BoardGameGeek comme source, conformément aux conditions d'utilisation de son API.
- **Jeux importés en lecture seule :** les détails importés de BoardGameGeek ne sont modifiés par personne, utilisateurs et administrateur compris, car les conditions d'utilisation de son API interdisent de modifier les données. Ils ne peuvent être que remplacés par une nouvelle importation. Les colonnes propres à MeepleZone (`statut`, `modifie_le`, etc.) se gèrent normalement. Une règle du code, et non de la base de données.
- **Validation :** un jeu créé à la main commence à `en_attente`. Il n'est alors visible que pour la personne qui l'a créé, qui peut l'ajouter à sa collection. L'administrateur le passe à `valide` (visible pour tous) ou à `refuse`. Les jeux importés de BoardGameGeek sont `valide`.
- Au début, l'administrateur valide par une mise à jour manuelle dans la base de données; une page d'administration est l'objectif à terme.
- **Modification d'un jeu validé :** elle le ramène à `en_attente` (règle appliquée par le code). C'est surtout la couverture qui justifie ce contrôle.
- **Recherche et doublons :** les extensions `unaccent` et `pg_trgm` sont installées. La fonction `unaccent_immuable`, qui enveloppe `unaccent` en la déclarant immuable (condition pour l'utiliser dans une colonne calculée et dans un index), est créée par la migration `AjoutRechercheTrigrammes`, seule instruction SQL manuscrite des migrations.
- **Distinguer des jeux de même nom :** le nom n'est pas unique. L'identifiant d'un jeu importé est son `bgg_id`. Avant de créer un jeu, la recherche affiche le nom, l'année et l'éditeur pour que la personne reconnaisse un jeu déjà présent.

### Table `mode_jeu`

Le mode de jeu répond à la première question qu'on se pose sur un jeu : qui joue contre qui. Un jeu a **au plus un mode** (relation un à plusieurs : un mode classe plusieurs jeux). Les modes sont dans une table, et non dans une liste fixe du code, pour qu'ajouter un mode soit une simple ligne de données, et pour que chacun ait une description (par exemple une infobulle à l'écran).

| Colonne | Type | Contraintes | Description |
|---|---|---|---|
| `id` | `uuid` | `PRIMARY KEY` | Identifiant du mode. |
| `nom` | `text` | `NOT NULL`, `UNIQUE` | Nom du mode, tel qu'affiché (par exemple « Coopératif »). |
| `description` | `text` | | Explication du mode, pour l'infobulle, sur une ou plusieurs lignes. |
| `cree_le` | `timestamptz` | `NOT NULL`, `DEFAULT now()` | Moment de la création (UTC). |

Règles :

- Les modes initiaux sont chargés par les données initiales : compétitif, coopératif, semi-coopératif et par équipes. Seul l'administrateur modifie la liste.
- Un jeu jouable seul se reconnaît à `joueurs_min = 1`; aucune colonne ne s'y ajoute.
- À l'importation d'un jeu de BoardGameGeek, ses mécaniques « Cooperative Game », « Semi-Cooperative Game » et « Team-Based Game » donnent le mode correspondant; sans aucune des trois, le jeu est compétitif. Cette correspondance est faite par le code.
- Un mode encore utilisé ne peut pas être supprimé (`ON DELETE RESTRICT`).

### Table `mecanique`

Une mécanique de jeu (par exemple « gestion de main » ou « pose d'ouvriers »). La liste est **courte et choisie par MeepleZone** (une vingtaine de mécaniques, en français), chargée par les données initiales, plutôt que la liste complète de BoardGameGeek qui en compte près de deux cents.

| Colonne | Type | Contraintes | Description |
|---|---|---|---|
| `id` | `uuid` | `PRIMARY KEY` | Identifiant de la mécanique. |
| `nom` | `text` | `NOT NULL`, `UNIQUE` | Nom de la mécanique, en français. |
| `description` | `text` | | Explication de la mécanique, sur une ou plusieurs lignes. Le type `text` de PostgreSQL n'a pas de limite de longueur et conserve les sauts de ligne. |
| `bgg_id` | `integer` | `UNIQUE` | Identifiant de la mécanique correspondante chez BoardGameGeek, quand il en existe une. Sert à relier les jeux importés. |
| `cree_le` | `timestamptz` | `NOT NULL`, `DEFAULT now()` | Moment de la création (UTC). |

Règles :

- Seul l'administrateur modifie la liste. Une personne qui crée un jeu choisit parmi les mécaniques existantes.
- À l'importation d'un jeu de BoardGameGeek, une mécanique de BoardGameGeek sans correspondance (`bgg_id`) dans la liste est ignorée.
- La liste initiale des mécaniques et des modes est proposée dans un document à part, [mecaniques-initiales.md](mecaniques-initiales.md).

### Table `jeu_mecanique`

Table de liaison pure entre un jeu et ses mécaniques (relation plusieurs à plusieurs).

| Colonne | Type | Contraintes | Description |
|---|---|---|---|
| `jeu_id` | `uuid` | `NOT NULL`, `REFERENCES jeu(id) ON DELETE CASCADE` | Le jeu. |
| `mecanique_id` | `uuid` | `NOT NULL`, `REFERENCES mecanique(id) ON DELETE RESTRICT` | La mécanique. |

Contrainte sur la table : `PRIMARY KEY (jeu_id, mecanique_id)`.

Règles :

- La suppression d'un jeu supprime ses liens. Une mécanique encore utilisée ne peut pas être supprimée.

## Collection

La collection d'une personne est l'ensemble de ses lignes dans `possession` : le jeu qu'elle possède, la note qu'elle lui donne, son commentaire et le nombre de parties jouées. Il n'existe pas de table « collection ».

```mermaid
erDiagram
    utilisateur ||--o{ possession : "possede"
    jeu ||--o{ possession : "est possede par"

    possession {
        uuid id PK
        uuid utilisateur_id FK
        uuid jeu_id FK
        smallint note "1 à 10, nullable"
        text commentaire "nullable"
        int parties_jouees
        timestamptz cree_le
        timestamptz modifie_le
    }
```

La visibilité de la collection est une préférence de la personne : elle est dans `utilisateur.visibilite_collection` et vaut pour la collection entière.

### Table `possession`

Un jeu du catalogue dans la collection d'une personne. Chaque ligne relie un utilisateur à un jeu et porte les données propres à cette personne.

| Colonne | Type | Contraintes | Description |
|---|---|---|---|
| `id` | `uuid` | `PRIMARY KEY` | Identifiant de la possession. |
| `utilisateur_id` | `uuid` | `NOT NULL`, `REFERENCES utilisateur(id) ON DELETE CASCADE` | La personne qui possède le jeu. Ses données de collection disparaissent avec son compte. |
| `jeu_id` | `uuid` | `NOT NULL`, `REFERENCES jeu(id) ON DELETE RESTRICT` | Le jeu possédé. Un jeu qui figure dans une collection ne peut pas être supprimé par mégarde. |
| `note` | `smallint` | `CHECK (note BETWEEN 1 AND 10)`¹ | Note personnelle de 1 à 10, comme sur BoardGameGeek. Vide quand la personne n'a pas noté le jeu. |
| `commentaire` | `text` | | Commentaire personnel, sur une ou plusieurs lignes. |
| `parties_jouees` | `integer` | `NOT NULL`, `DEFAULT 0`, `CHECK (parties_jouees >= 0)`¹ | Nombre de parties jouées, tenu comme un simple compteur. |
| `cree_le` | `timestamptz` | `NOT NULL`, `DEFAULT now()` | Moment où le jeu est entré dans la collection (UTC). |
| `modifie_le` | `timestamptz` | `NOT NULL`, `DEFAULT now()` | Moment de la dernière modification (UTC), mis à jour par l'application. |

Contrainte sur la table : `UNIQUE (utilisateur_id, jeu_id)`. Une personne possède un jeu une seule fois; les exemplaires multiples ne sont pas gérés.

Règles :

- **Ajouter un jeu à sa collection** crée une ligne. Une personne peut y ajouter un jeu qu'elle a créé et qui est encore `en_attente`.
- **Retirer un jeu** supprime la ligne, donc la note, le commentaire et le nombre de parties de cette personne pour ce jeu. L'interface demande une confirmation. La suppression est définitive : il n'y a pas de désactivation (« suppression logique »), ce qui est plus simple à gérer et ne laisse aucune donnée personnelle derrière.
- **Visibilité :** les amis acceptés voient la collection quand `utilisateur.visibilite_collection` vaut `amis`, avec les notes, les commentaires et le nombre de parties. La collection montrée aux autres **n'inclut que les jeux `valide`** : un jeu encore en attente de validation reste visible seulement pour la personne qui l'a créé.
- **Compteur de parties :** un simple nombre. Si le produit demande un jour de consigner chaque partie (date, personnes présentes), une table `partie` s'ajoutera.
- Pas d'état de possession (liste de souhaits, vendu, prêté) dans cette version.

## Amitiés

Deux tables se partagent le travail :

- **`demande_amitie`** est le parcours d'une demande, de son envoi jusqu'à la réponse. Elle sait **qui a demandé** et **à qui**.
- **`amitie`** est la liste des amitiés acceptées. Une amitié est symétrique : elle ne dit pas qui a demandé.

Accepter une demande est une **transaction** : la ligne de `amitie` est créée et la demande est supprimée, ou bien rien ne change.

```mermaid
erDiagram
    utilisateur ||--o{ demande_amitie : "envoie"
    utilisateur |o--o{ demande_amitie : "recoit"
    utilisateur ||--o{ amitie : "est ami (a)"
    utilisateur ||--o{ amitie : "est ami (b)"

    demande_amitie {
        uuid id PK
        uuid demandeur_id FK
        uuid destinataire_id FK "nullable"
        text courriel_destinataire "nullable, collation ICU"
        text code_destinataire "nullable"
        text statut "en_attente, ignoree, rejetee, annulee"
        timestamptz cree_le
        timestamptz modifie_le
    }

    amitie {
        uuid utilisateur_a_id PK, FK
        uuid utilisateur_b_id PK, FK
        timestamptz cree_le
    }
```

### Code d'amitié

Le code est la colonne `utilisateur.code_amitie` (voir la table `utilisateur`).

- Le code compte 8 caractères choisis parmi les lettres majuscules et les chiffres de 2 à 9, sans `0`, `O`, `1` ni `I`, qui se confondent. Il est enregistré sans trait d'union et affiché en deux groupes de quatre (par exemple `AB3K-9XQ2`). À la saisie, le trait d'union est ignoré et les lettres sont mises en majuscules.
- Il est généré au hasard à la création du compte. Si le code existe déjà, un autre est tiré.
- La personne peut **générer un nouveau code** : l'ancien cesse de valoir. Les demandes et les amitiés existantes ne changent pas, car elles se rattachent à l'identifiant de la personne, et non au code.

### Table `demande_amitie`

Une demande d'amitié en cours, refusée ou annulée. Elle est faite avec le code d'amitié d'une personne, ou avec un courriel, qu'il appartienne ou non à un compte.

La demande conserve **ce qui a été saisi** (le code ou le courriel), qui ne change plus ensuite. Elle n'est **rattachée à un compte** (`destinataire_id`) que lorsque la personne visée est établie :

| Demande | Rattachement à un compte |
|---|---|
| Par code d'amitié | À l'envoi. |
| Par courriel déjà vérifié par un compte | À l'envoi. |
| Par courriel sans compte, ou non vérifié | Quand un compte vérifie ce courriel. |

| Colonne | Type | Contraintes | Description |
|---|---|---|---|
| `id` | `uuid` | `PRIMARY KEY` | Identifiant de la demande. |
| `demandeur_id` | `uuid` | `NOT NULL`, `REFERENCES utilisateur(id) ON DELETE CASCADE` | La personne qui demande. |
| `destinataire_id` | `uuid` | `REFERENCES utilisateur(id) ON DELETE CASCADE` | La personne qui reçoit la demande, une fois la demande rattachée à son compte. |
| `courriel_destinataire` | `text` (collation ICU) | | Courriel saisi, pour une demande par courriel. |
| `code_destinataire` | `text` | | Code d'amitié saisi, sans trait d'union et en majuscules, pour une demande par code. |
| `statut` | `text` | `NOT NULL`, `DEFAULT 'en_attente'`, `CHECK (statut IN ('en_attente', 'ignoree', 'rejetee', 'annulee'))`¹ | État de la demande (voir ci-dessous). |
| `cree_le` | `timestamptz` | `NOT NULL`, `DEFAULT now()` | Moment de l'envoi (UTC). |
| `modifie_le` | `timestamptz` | `NOT NULL`, `DEFAULT now()` | Moment du dernier changement d'état (UTC), mis à jour par l'application. |

Contraintes sur la table :

- `CHECK ((courriel_destinataire IS NULL) <> (code_destinataire IS NULL))`¹ : exactement une saisie, un courriel ou un code.
- `CHECK (code_destinataire IS NULL OR destinataire_id IS NOT NULL)`¹ : une demande par code est toujours rattachée à un compte.
- `CHECK (demandeur_id <> destinataire_id)`¹ : on ne se demande pas soi-même en ami.
- Deux index uniques partiels, `(demandeur_id, destinataire_id)` et `(demandeur_id, courriel_destinataire)`, limités aux lignes `WHERE statut <> 'annulee'` : une seule demande à la même personne et une seule au même courriel, sans compter les demandes annulées.
- Un index sur `destinataire_id`, pour retrouver les demandes reçues, et un index sur `courriel_destinataire`, pour retrouver les demandes à rattacher au moment où un courriel est vérifié.

Règles :

- **Ce que voit la personne qui demande :** `en_attente` et `ignoree` s'affichent toutes deux comme « en attente » (elle ne peut pas savoir qu'on l'a ignorée); `rejetee` s'affiche comme « rejetée ». Elle voit le courriel ou le code qu'elle a saisi. Pour une demande **par courriel**, jamais le nom ni la photo du compte correspondant avant l'acceptation : sans cela, la demande révélerait qui est inscrit. Pour une demande **par code d'amitié** (`code_destinataire` renseigné), elle voit aussi le nom et la photo tant que la demande s'affiche « en attente », et plus après un rejet ([ADR 0019](../adr/0019-photo-de-profil.md)). `destinataire_id` seul ne suffit pas à les montrer, puisqu'une demande par courriel peut aussi être rattachée à un compte.
- **Ce que fait la personne qui reçoit :** accepter (la demande disparaît et l'amitié naît), rejeter (`rejetee`) ou ignorer (`ignoree`, pour la retirer de sa boîte sans le dire). Elle voit les demandes rattachées à son compte, et seulement celles-là : une demande faite avec son code d'amitié est visible dès son envoi, même sans courriel; une demande faite avec son courriel ne l'est qu'une fois ce courriel vérifié.
- **Annuler :** la personne qui demande peut annuler sa demande à tout moment, quel que soit l'état, y compris retirer de sa liste une demande rejetée. La ligne passe à `annulee` et n'est plus visible nulle part : ni dans les listes, ni dans la limite des demandes envoyées, ni dans les demandes croisées et les doublons, ni dans le rattachement à la vérification d'un courriel, ni dans la règle de visibilité de la photo. Une nouvelle demande à la même personne est une nouvelle ligne.
- **Effacement des demandes annulées :** une demande annulée est conservée au moins 24 heures après son envoi (`cree_le`). Sans tâche planifiée, les demandes annulées plus anciennes sont effacées à la demande suivante de la même personne : si elle n'en fait aucune autre, elles restent.
- **Limite :** une personne a au plus **5** demandes envoyées à la fois, y compris les demandes `rejetee` : tout ce qui figure dans la liste de ses demandes compte, ce qui exclut les demandes annulées. Le nombre est un paramètre de configuration, et la règle est appliquée par le code. Comme les demandes ne s'expirent pas (cela exigerait une tâche planifiée), annuler une demande, ou retirer de la liste une demande rejetée, est le moyen de libérer une place.
- **Demandes croisées :** si une personne demande l'amitié de quelqu'un dont elle a déjà une demande en attente, rattachée à son compte, la demande existante est acceptée au lieu d'en créer une seconde. Une demande non rattachée, donc invisible, n'est jamais acceptée de cette façon.
- **Doublons :** quand la personne visée a déjà une demande de la même personne, aucune seconde demande n'est créée et aucune erreur n'est signalée. Une personne qui possède à la fois le code et le courriel d'une autre peut ainsi déduire qu'ils vont ensemble, et associer le courriel au nom montré par la demande par code : risque jugé faible, puisque ces deux renseignements viennent normalement de la personne elle-même. Dans l'ordre inverse, la demande par courriel reste la seule et ne montre ni nom ni photo.
- **Rattachement à la vérification d'un courriel :** les demandes non rattachées faites à ce courriel reçoivent `destinataire_id`; la saisie est conservée. Une demande est plutôt supprimée si la même personne en a déjà une rattachée au compte, si les deux personnes sont déjà amies, ou si elle vient de ce compte. Ce rattachement sera mis en œuvre avec la vérification du courriel.
- **Changement de courriel :** les demandes rattachées suivent le compte et restent visibles. Les demandes non rattachées à l'ancien courriel le demeurent.
- **Demande à soi-même par courriel :** refusée par le code, qui compare le courriel saisi avec celui du compte.
- **Courriels :** quand une demande est créée, un avis est envoyé à la personne visée si elle a un courriel vérifié. Pour un courriel sans compte vérifié, une invitation est envoyée seulement si la personne qui demande l'a choisi. Un compte technique n'a ni avis ni invitation. La réponse affichée est la même qu'un compte existe ou non; un envoi qui échoue ne change rien à la demande.
- **Limites quotidiennes :** sur 24 heures, comptées par `cree_le` quel que soit l'état de la demande. Une personne fait au plus **5** demandes par courriel; la suivante est refusée, et une demande par code reste possible. Au-delà de **5** demandes par code ou par courriel, ses demandes ne sont plus accompagnées d'un courriel. Une même adresse reçoit des courriels pour au plus **3** demandes, tous comptes confondus; les suivantes sont créées sans courriel et sans le signaler. Les nombres sont des paramètres de configuration, et les règles sont appliquées par le code. Les demandes acceptées, supprimées, ne comptent plus.
- Le courriel d'une demande non rattachée est conservé tant que la ligne existe : après une annulation, jusqu'à l'effacement des demandes annulées (voir plus haut), et au plus tard à la suppression du compte de la personne qui demande. Les demandes rattachées à un compte disparaissent aussi avec lui.

### Table `amitie`

Une amitié acceptée. Elle relie deux utilisateurs de façon symétrique, sans dire qui a fait la demande.

| Colonne | Type | Contraintes | Description |
|---|---|---|---|
| `utilisateur_a_id` | `uuid` | `NOT NULL`, `REFERENCES utilisateur(id) ON DELETE CASCADE` | Un des deux amis. |
| `utilisateur_b_id` | `uuid` | `NOT NULL`, `REFERENCES utilisateur(id) ON DELETE CASCADE` | L'autre ami. |
| `cree_le` | `timestamptz` | `NOT NULL`, `DEFAULT now()` | Moment de l'acceptation (UTC) : « amis depuis ». |

Contraintes sur la table :

- `PRIMARY KEY (utilisateur_a_id, utilisateur_b_id)`
- `CHECK (utilisateur_a_id < utilisateur_b_id)`¹ : l'ordre est fixe, donc une amitié n'existe qu'**une seule fois**, quel que soit celui qui a demandé.
- Un index sur `utilisateur_b_id`, pour retrouver les amitiés d'une personne qui se trouve de ce côté.

Règles :

- Les amis d'une personne : les lignes où elle apparaît de l'un ou l'autre côté (`:moi IN (utilisateur_a_id, utilisateur_b_id)`), en retenant l'autre côté.
- **Défaire une amitié** supprime la ligne, après une page de confirmation qui explique les conséquences. La personne peut ensuite redemander l'amitié.
- Une amitié ne se modifie pas : la table n'a pas de `modifie_le`.
- Une même paire ne peut pas avoir à la fois une amitié et une demande en cours (règle du code).
- Ce sont les amis acceptés qui voient la collection d'une personne dont `visibilite_collection` vaut `amis`.

## Reste à décider

Comptes :

- Mise en œuvre de l'ajout et de la modification du courriel ([ADR 0016](../adr/0016-ajout-et-modification-du-courriel.md)). L'écran du profil rappelle qu'un courriel vérifié est nécessaire pour recevoir les demandes d'amitié faites par courriel et les communications.
- Vérification du courriel par un lien envoyé par l'application (colonne `utilisateur.courriel_verifie_le`), selon l'[ADR 0017](../adr/0017-verification-du-courriel.md). L'envoi de courriels reste à mettre en place.

Catalogue :

- Qui peut modifier un jeu créé par un utilisateur (administrateur, créateur, personnes qui possèdent le jeu).
- Provenance des jeux de BoardGameGeek : colonne `source` ou compte technique « BoardGameGeek ».
- Champs réellement fournis par l'API de BoardGameGeek, et quantité de données conservées, à préciser une fois la clé d'accès obtenue et la réponse reçue.
- Langue des noms et des descriptions importés (en anglais chez BoardGameGeek).
- Description du jeu, concepteurs et catégories : non retenus pour l'instant.

Collection :

- Visibilité plus fine que la collection entière (par jeu, par groupe d'amis), prévue pour une version 2.
- Liste de souhaits, ou autre état d'un jeu dans la collection.
- Table `partie` pour consigner chaque partie jouée.

Amitiés :

- Annuler une demande rejetée puis la renvoyer permet d'insister auprès de quelqu'un qui a refusé : risque jugé acceptable pour le produit minimal viable.
- Blocage d'un utilisateur.
- Durée de conservation du courriel d'une demande non rattachée.
- Moyen, pour la personne invitée, de ne plus recevoir d'invitations.

### À surveiller

- Volume des annexes : si la base grossit trop, le `contenu` pourra être déplacé vers le disque ou un stockage d'objets sans modifier les références (`photo_id`, `couverture_id`). Le changement n'est pas préparé pour l'instant.

## Historique des versions

| Version | Date | Changement |
|---|---|---|
| 0.1 | 13 octobre 2026 | Première version : `utilisateur`, `identite_externe` et `annexe`. |
| 0.2 | 13 octobre 2026 | Ajout du catalogue de jeux, de la collection et des amitiés; colonnes `utilisateur.code_amitie` et `utilisateur.visibilite_collection`. |
| 0.3 | 14 octobre 2026 | Publication des onze tables en un seul document. `sujet_id` devient `identifiant_compte_externe`; `cree_par_id` est obligatoire (`ON DELETE RESTRICT`), avec le compte technique « Utilisateur supprimé » (ADR 0006); `modifie_le` est mis à jour par l'application, sans déclencheur; marqueur `¹` pour les contraintes aussi vérifiées dans le code. |
| 0.4 | 17 octobre 2026 | `courriel_verifie_le` passe de `identite_externe` à `utilisateur` : la vérification porte sur le courriel du compte, qui appartient à la personne; le courriel d'une connexion externe devient une information. Reformulation de textes (suppression de compte, noms des clés étrangères). |
| 0.5 | 20 octobre 2026 | `utilisateur.courriel` et `identite_externe.courriel` deviennent facultatifs (ADR 0004, règle 5) : la connexion ne dépend pas du courriel, et un compte peut être créé sans lui, avec l'ajout confirmé par code plus tard. Contrainte `CHECK (courriel = btrim(courriel) AND courriel <> '')` sur `utilisateur` et sur `identite_externe`; l'unicité ne s'applique qu'aux courriels présents. |
| 0.6 | 22 octobre 2026 | Index non unique `ix_identite_externe_courriel` sur `identite_externe.courriel`, pour la détection d'un compte probable à la première connexion (ADR 0004, règle 1). |
| 0.7 | 11 novembre 2026 | Migration du catalogue : `mode_jeu`, `mecanique`, `jeu` et `jeu_mecanique`, avec les quatre modes de jeu et les 23 mécaniques initiales (identifiants fixes de version 7). Le schéma compte dix tables, et non onze comme l'indiquait la version 0.3. |
| 0.8 | 11 novembre 2026 | Migration de `possession` (collection de chaque utilisateur), avec ses contraintes `CHECK`, ses clés étrangères et l'unicité du couple (`utilisateur_id`, `jeu_id`). |
| 0.9 | 14 novembre 2026 | Données initiales de `utilisateur` : les comptes techniques « Système » et « Utilisateur supprimé » (rôle `systeme`, identifiants fixes de version 7, codes d'amitié fictifs `SYSTEME2` et `EFFACE22`). |
| 0.10 | 17 novembre 2026 | `jeu.nom_recherche` : colonne calculée stockée avec index de trigrammes, extension `pg_trgm` et fonction `unaccent_immuable` ([ADR 0015](../adr/0015-recherche-sans-accents.md)). |
| 0.11 | 27 novembre 2026 | Migration des amitiés : `demande_amitie` et `amitie`, avec leurs contraintes `CHECK`, leurs clés étrangères et leurs index, dont un index non unique sur `demande_amitie.courriel_destinataire`. Les dix tables du schéma sont migrées. |
| 0.12 | 27 novembre 2026 | Colonne `demande_amitie.code_destinataire` : la demande conserve la saisie (code ou courriel) et n'est rattachée à un compte que lorsque la personne visée est établie. `destinataire_id` n'est plus exclusif avec `courriel_destinataire`. Une demande par code est visible sans courriel vérifié (ADR 0004, règles 3 et 5). `courriel_verifie_le` ne dépend que du code envoyé par MeepleZone. |
| 0.13 | 28 novembre 2026 | Règles des demandes d'amitié : les demandes rejetées comptent dans la limite de 5; au rattachement, une demande entre deux personnes déjà amies est supprimée. Courriel du compte : unicité limitée aux courriels vérifiés et enregistrement dès la saisie ([ADR 0016](../adr/0016-ajout-et-modification-du-courriel.md) et [ADR 0017](../adr/0017-verification-du-courriel.md)). La vérification du courriel se fait par un lien, et non plus par un code. Migrations : index unique limité aux courriels vérifiés et table `demande_verification`. |
| 0.14 | 30 novembre 2026 | Photo de profil téléversée par la personne : formats, limites, image conservée, visibilité et cache. Une demande d'amitié par code montre le nom et la photo tant qu'elle est en attente ([ADR 0019](../adr/0019-photo-de-profil.md)). Aucune migration. |
| 0.15 | 5 décembre 2026 | Demandes d'amitié annulées : annuler marque la demande `annulee` au lieu de la supprimer, les index uniques deviennent partiels et les demandes annulées sont effacées après au moins 24 heures. |
| 0.16 | 5 décembre 2026 | Courriels des demandes d'amitié (avis et invitation) et limites quotidiennes par personne et par adresse. Aucune migration. |

Le numéro de version monte à chaque ajout ou modification importante du schéma. La version 1.0 correspondra au schéma complet du produit minimal viable.
