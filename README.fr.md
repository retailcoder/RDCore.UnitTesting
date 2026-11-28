# RDCore.UnitTesting
<sup>_This document is available in [English](./README.md)_</sup>

![VIVAT CUCUMIS](./assets/vivat-cucumis-stonecore.png)
<h6 align='center'>V I V A T ❤️ C U C U M I S ™</h6>
<p align='center'><small><a href='https://rubberduckvba.ca'>rubberduckvba.ca</a></small></p>
<hr/>

## Aperçu

RDCore.UnitTesting est l'extension de tests unitaires de la plateforme [RDCore](https://github.com/rubberduck-vba/RDCore), pour le code RD-VBA. Elle est en construction et fournira :

| Partie | Rôle |
|---|---|
| **Modules et méthodes de test** | Des annotations font d'un module standard un module de test et de ses procédures des tests, avec leurs méthodes d'initialisation et de nettoyage. L'extension les trouve et signale un test qui ne peut pas s'exécuter. |
| **`Assert`** | L'objet avec lequel un test vérifie ses résultats : `Assert.AreEqual`, `Assert.IsTrue`, `Assert.Fail` et les autres membres de l'`Assert` du Rubberduck legacy. |
| **Lignes de données** | Les annotations `@TestCase` exécutent une méthode de test une fois par ligne d'arguments, chaque ligne avec son propre résultat. |
| **`rdc test`** | Exécute les tests d'un espace de travail à partir de la ligne de commande, affiche chaque résultat et se termine avec un code qu'une compilation peut vérifier. |

L'extension s'exécute dans la plateforme RDCore, à côté de son serveur de langage. Elle démarre avec la plateforme et déclare les annotations de test, que la plateforme complète et décrit. Elle découvre les tests d'un module et signale ceux qui ne peuvent pas s'exécuter, sous des codes `RDT`. Elle n'exécute pas de tests.

[![NuGet](https://img.shields.io/nuget/vpre/RDCore.UnitTesting.Protocol)](https://www.nuget.org/packages/RDCore.UnitTesting.Protocol)
[![Build and Test](https://github.com/rubberduck-vba/RDCore.UnitTesting/actions/workflows/build.yml/badge.svg)](https://github.com/rubberduck-vba/RDCore.UnitTesting/actions/workflows/build.yml)
[![Coverage](https://img.shields.io/endpoint?url=https://raw.githubusercontent.com/rubberduck-vba/RDCore.UnitTesting/badges/coverage.json)](https://github.com/rubberduck-vba/RDCore.UnitTesting/actions/workflows/build.yml)

## Installation

RDCore.UnitTesting est en développement **pré-alpha**. L'extension est publiée à partir des sources dans une plateforme : `PublishExtension.ps1` la compile et la publie dans le dossier `Extensions` de la plateforme, où le serveur de langage la charge quand `RDCore.UnitTesting` figure dans sa liste des extensions permises.

```
./PublishExtension.ps1 -PlatformRoot <dossier de la plateforme>
```

Son protocole de test, le paquet RDCore.UnitTesting.Protocol, est publié sur NuGet en préversion à chaque étiquette de version, pour un client qui affiche les tests :

```
dotnet add package RDCore.UnitTesting.Protocol --prerelease
```

## Compiler à partir des sources

À partir de la racine du dépôt, avec le SDK .NET 11 :

```
dotnet build RDCore.UnitTesting.slnx
dotnet test RDCore.UnitTesting.slnx
```

L'extension se compile avec le paquet [RDCore.SDK](https://github.com/rubberduck-vba/RDCore.SDK) de NuGet.

## Documentation

- [Aperçu](https://rubberduck-vba.github.io/RDCore.UnitTesting/index.fr.html)
- [Diagnostics](https://rubberduck-vba.github.io/RDCore.UnitTesting/diagnostics/)
- [API](https://rubberduck-vba.github.io/RDCore.UnitTesting/api/)

## Voir aussi

- [La documentation de RDCore.UnitTesting](https://rubberduck-vba.github.io/RDCore.UnitTesting/index.fr.html)
- [RDCore](https://github.com/rubberduck-vba/RDCore) : la plateforme, son _runtime_ et son serveur de langage
- [RDCore.SDK](https://github.com/rubberduck-vba/RDCore.SDK) : le modèle du langage et l'infrastructure commune sur lesquels reposent chaque composant et chaque extension de RDCore
- [Code de conduite](https://github.com/rubberduck-vba/RDCore/blob/main/CODE_OF_CONDUCT.fr.md)
- [Contribuer](https://github.com/rubberduck-vba/RDCore/blob/main/CONTRIBUTING.md) : ouvert aux individus selon le [CLA de RDCore](https://github.com/rubberduck-vba/RDCore/blob/main/CLA.fr.md), une seule signature pour tous les dépôts de RDCore; les contributions corporatives sont prévues

> [!IMPORTANT]
> **Licence :** RDCore.UnitTesting est distribué sous la licence **MIT** ([LICENSE](LICENSE)). [NOTICE.md](NOTICE.md) est l'avis de la bibliothèque.

<hr/>
<p align='center'><img alt='Logo™ 9562-7303 Québec inc.' src='./assets/vector-ducky.svg' style='width:200px; align:center;' /></p>
<h6 align='center'>V I V A T ❤️ C U C U M I S ™</h6>
<p align='center' style='font-size:8pt;'>
<small>© Copyright <strong>9562-7303 Québec inc.</strong> (2026)<br/><em>Seul, &quot;Rubberduck&quot; est utilisé pour fins de référence au projet open-source legacy <strong>utilisé publiquement ainsi depuis 2015</strong> et sans lien ni affiliation avec tout tiers détenteur d'une marque semblable dans quelque juridiction que ce soit.<br/>&quot;Rubberduck VBA&quot;, &quot;RDCore&quot; et &quot;VIVAT CUCUMIS&quot; sont des marques de commerce revendiquées par 9562-7303 Québec inc. (en attente); Toutes les marques appartiennent à leur détenteur respectif.<br/>RDCore.UnitTesting n'est pas un produit de Microsoft et n'est pas affilié à Microsoft, ni directement, ni indirectement.</em><br/><br/><em>If used alone, &quot;Rubberduck&quot; is used as a reference to the legacy open-source project <strong>the same way it has been used publicly since 2015</strong> and without any links or affiliation with any third-party trademark holders of a similar trademark in any jurisdiction.<br/>&quot;Rubberduck VBA&quot;, &quot;RDCore&quot; and &quot;VIVAT CUCUMIS&quot; are trademarks claimed by 9562-7303 Québec inc. (pending). All trademarks belong to their respective owners.<br/>RDCore.UnitTesting is not a Microsoft product and is not affiliated with Microsoft, directly or indirectly.</em></small>
</p>
