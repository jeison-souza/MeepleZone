---
title: "Les bibliothèques et les outils open source : quoi, et pourquoi"
date: 2026-12-01
draft: false
tags: ["Jalon 4", "Open source", "Bibliothèques", "Licences"]
categories: ["Carnet de route"]
---

MeepleZone s'appuie sur de nombreux composants publiés par d'autres, connus sous le nom de logiciels libres ou *open source* et offerts gratuitement à condition de respecter leur licence d'utilisation. Cet article fait l'inventaire de ce qui a été retenu, de la raison du choix et de ce qui est à surveiller. Les numéros de version sont ceux de la branche principale au 1er décembre 2026.

Il n'y a pas de règle unique pour choisir une bibliothèque. Certaines sont là par habitude. Pour d'autres, un comparatif a été demandé à l'IA, un usage encore nouveau pour moi : quelques choix étaient évidents, d'autres se sont faits après avoir regardé des exemples de code et d'utilisation, pour l'élégance ou pour les fonctionnalités. Comptent aussi l'activité du projet, ce que d'autres développeurs utilisent et la facilité d'obtenir de l'aide auprès d'une communauté déjà bien établie. Le poids de chaque critère dépend de l'usage : la bibliothèque est-elle critique pour le système, ou facile à remplacer plus tard?

Une licence payante, en revanche, élimine d'emblée une option, puisque le projet n'a pour l'instant ni cadre commercial ni source de revenus pour en assumer le coût.

## 1. La base : l'application

| Composant | Version | Licence | Rôle |
|---|---|---|---|
| [.NET et ASP.NET Core (Blazor Web App)](https://github.com/dotnet/aspnetcore) | 10 | MIT | Langage C#, serveur web, interface et authentification Google et Microsoft |
| [MudBlazor](https://www.nuget.org/packages/MudBlazor) | 9.12.0 | MIT | Composants de l'interface utilisateur |

**.NET et Blazor.** Après près de trente ans de développement, surtout côté serveur, C# et .NET sont un terrain connu. Le projet était ambitieux et le temps court : pas question d'ajouter l'apprentissage d'un nouveau langage, même s'il aurait peut-être été plus facile. Blazor est une recommandation de l'IA : développant surtout côté serveur, j'ai peu d'aisance avec l'interface utilisateur, et l'argument d'un ensemble modulaire autour d'un serveur en C# m'a convaincu. C'était aussi l'occasion d'apprendre une technologie plus récente. L'apprentissage reste superficiel pour l'instant; il est prévu de l'approfondir après les livrables obligatoires, avec beaucoup plus de temps et sans la contrainte des dates de remise.

**MudBlazor.** La bibliothèque a été [retenue pour réduire le temps de développement de l'interface]({{< relref "/posts/jalon-01/03-priorisation-et-identite" >}}), sur la recommandation de l'IA. Le gain a un prix, [raconté au Jalon 3]({{< relref "/posts/jalon-03/06-developpement" >}}) : sans le temps d'approfondir la bibliothèque, il est difficile de juger ou de corriger le code produit pour l'interface. Un [menu qui ne s'ouvrait pas]({{< relref "/posts/jalon-02/01-architecture-et-donnees.md" >}}) en a donné un exemple.

Avec la même contrainte de temps, je choisirais peut-être pour l'interface un cadre JavaScript que je connais un peu mieux, comme AngularJS, même s'il n'est plus maintenu. J'aurais ainsi pu contribuer davantage à l'aspect visuel du site.

## 2. Les données

| Composant | Version | Licence | Rôle |
|---|---|---|---|
| [PostgreSQL](https://www.postgresql.org/about/licence/) | 18 | PostgreSQL License | Base de données, avec les extensions `unaccent` et `pg_trgm` |
| [Entity Framework Core](https://www.nuget.org/packages/Microsoft.EntityFrameworkCore) | 10.0.14 | MIT | Correspondance entre objets et tables, migrations |
| [Npgsql (fournisseur EF Core)](https://www.nuget.org/packages/Npgsql.EntityFrameworkCore.PostgreSQL) | 10.0.3 | PostgreSQL License | Connexion d'EF Core à PostgreSQL |
| [EFCore.NamingConventions](https://www.nuget.org/packages/EFCore.NamingConventions) | 10.0.1 | Apache 2.0 | Noms de tables et de colonnes en `snake_case` |
| [Scrutor](https://github.com/khellang/Scrutor) | 7.0.0 | MIT | Enregistrement des gestionnaires et des dépôts par balayage |
| [SkiaSharp](https://www.nuget.org/packages/SkiaSharp) | 4.158.0 | MIT | Traitement des images |

**PostgreSQL et Npgsql.** MySQL, MariaDB et PostgreSQL ont été comparés ([ADR 0005](https://github.com/jeison-souza/MeepleZone/blob/main/docs/adr/0005-base-de-donnees.md)). PostgreSQL l'a emporté pour son connecteur activement maintenu, son offre de service géré chez les fournisseurs consultés et ses migrations transactionnelles. Le choix a ensuite payé pour la [recherche sans accents et tolérante aux fautes de frappe]({{< relref "/posts/jalon-03/06-developpement" >}}) ([ADR 0015](https://github.com/jeison-souza/MeepleZone/blob/main/docs/adr/0015-recherche-sans-accents.md)).

**EFCore.NamingConventions.** Le code C# garde ses noms en PascalCase et la conversion vers `snake_case` est automatique, ce qui évite de nommer chaque colonne à la main.

**Scrutor.** Un nouveau gestionnaire ou un nouveau dépôt est enregistré sans intervention. La contrepartie, notée dans l'[ADR 0013](https://github.com/jeison-souza/MeepleZone/blob/main/docs/adr/0013-contexte-de-donnees-court-et-enregistrement-des-services.md), est une dépendance de plus et un enregistrement moins visible à la lecture.

**SkiaSharp.** Quatre bibliothèques de traitement d'images ont été comparées ([ADR 0020](https://github.com/jeison-souza/MeepleZone/blob/main/docs/adr/0020-bibliotheque-de-traitement-des-images.md)). SkiaSharp a été retenue : aucune clé ni condition de licence particulière, un entretien assuré par un éditeur établi et peu de code supplémentaire pour des photos de profil.

## 3. Les tests

| Composant | Version | Licence | Rôle |
|---|---|---|---|
| [xUnit v3](https://www.nuget.org/packages/xunit.v3) | 4.0.2 (paquet) | Apache 2.0 | Cadre de tests |
| [FluentAssertions](https://www.nuget.org/packages/FluentAssertions) | 8.11.0 | Licence communautaire de Xceed (voir plus bas) | Assertions lisibles |
| [AutoFixture](https://www.nuget.org/packages/AutoFixture) | 4.18.1 | MIT | Données de test générées |
| [FakeItEasy](https://www.nuget.org/packages/FakeItEasy) | 9.0.1 | MIT | Dépôts factices |
| [TimeProvider.Testing](https://www.nuget.org/packages/Microsoft.Extensions.TimeProvider.Testing) | 10.11.0 | MIT | Horloge contrôlée dans les tests |

**xUnit, FakeItEasy et AutoFixture.** La réponse la plus honnête est la force de l'habitude : ces outils font partie de mon quotidien professionnel, et aucune comparaison avec les autres options n'a été faite. Il fallait écrire des tests, et ils y aident beaucoup.

L'ensemble permet de [tester la logique d'affaires sans base de données]({{< relref "/posts/jalon-03/03-tester-ef-core-modele-sans-base-schema-avec-base.md" >}}). Une limite d'AutoFixture : les valeurs générées sont plausibles, mais parfois fausses pour le domaine (un « courriel » qui n'en est pas un). Un test qui en dépend doit fixer la valeur.

### Une licence à surveiller : FluentAssertions

Depuis la version 8, FluentAssertions n'est plus distribué sous une licence libre. La [licence communautaire de Xceed](https://www.nuget.org/packages/FluentAssertions/8.11.0/License) limite la gratuité à un usage non commercial; tout autre usage exige une licence payante. Un projet de cours entre dans ce cadre. Un passage à un usage commercial demanderait de payer ou de changer de bibliothèque, par exemple pour [AwesomeAssertions](https://github.com/AwesomeAssertions/AwesomeAssertions), une dérivation restée libre (licence Apache 2.0, encore entretenue en 2026).

Le passage à une licence commerciale était connu, mais pas la version à partir de laquelle il s'applique. Comme l'usage non commercial reste gratuit pour un projet de cours, la version 8 est restée. À la relecture de cet inventaire, un remplacement par une bibliothèque sous licence libre, [Shouldly](https://github.com/shouldly/shouldly) ou AwesomeAssertions, est prévu après le cours ([issue #255](https://github.com/jeison-souza/MeepleZone/issues/255)).

## 4. Le blogue et les outils

| Outil | Licence | Rôle |
|---|---|---|
| [Hugo](https://github.com/gohugoio/hugo) (édition Extended) | Apache 2.0 | Générateur du blogue |
| [PaperMod](https://github.com/adityatelange/hugo-PaperMod) | MIT | Thème, avec une feuille de style propre à MeepleZone |
| [claude-code-transcripts](https://github.com/simonw/claude-code-transcripts) | Apache 2.0 | Conversion des sessions de travail avec l'IA en pages lisibles |

**Hugo et PaperMod.** Le projet demandait un blogue, et le cours recommandait Hugo. Après un court échange avec un agent d'IA, il est apparu que, pour un blogue de cette taille, c'était l'option la plus souple et la moins coûteuse en développement.

Pour tester et déployer le site, GitHub Actions utilise aussi des actions publiées par d'autres et les images Docker officielles de .NET.

## 5. Ce qui a été écarté

- **SQLite**, jamais sérieusement envisagé en raison de ses limites.
- **Pomelo** (connecteur pour MySQL et MariaDB), écarté parce que le projet semblait à l'arrêt ([ADR 0005](https://github.com/jeison-souza/MeepleZone/blob/main/docs/adr/0005-base-de-donnees.md)).
- **Un médiateur** (par exemple MediatR), un dépôt générique et les décorateurs : ils ne seraient ajoutés que si un besoin réel les justifiait.
- **Testcontainers** : les tests portent sur la logique d'affaires, sans base réelle et sans Docker.

## 6. Ce qui est à retenir

Cette leçon dépasse MeepleZone et vient aussi de l'expérience. Des bibliothèques nées libres connaissent un tel succès qu'elles finissent par être vendues ou par devenir commerciales. Difficile d'en vouloir à leurs auteurs : qui refuserait une bonne somme? Mais il faut rester vigilant. Une simple mise à jour, faite pour corriger une faille de sécurité, peut faire passer d'une licence libre à une licence commerciale. AutoMapper et FluentAssertions en sont des exemples, parmi bien d'autres.

C'est à la fois la beauté et le risque de dépendre d'un travail souvent bénévole, porté par des personnes et des communautés. Les projets soutenus par de grandes organisations, comme la fondation Apache, Google ou Microsoft, me semblent moins exposés à ce risque, mais elles n'offrent pas toujours ce qui est recherché.
