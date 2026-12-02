# WawaBuilder

Builder d'équipements pour le serveur **Jondo** (Dofus 3, client 3.6.10.11).

C'est une copie complète du *Askawawa 2.73 Builder* (même interface, mêmes fonctions), devenue un projet
**indépendant** : rien n'est partagé avec le dépôt `Askawawa-2.73-Builder`, et les modifications de l'un ne
touchent jamais l'autre. Les équipements, panoplies et icônes viennent de Jondo ; le reste (sorts de classe,
wiki, compagnons, Bellaphone) est pour l'instant la copie de ce qu'avait le Builder 2.73.

## Mettre à jour avec Jondo

Double-cliquer sur **`Synchroniser-Jondo.cmd`** (à la racine de ce dossier). Le script :

1. compile l'outil `outils\WawaSync` la première fois (SDK .NET 10 nécessaire) ;
2. relit Jondo et le client, puis réécrit `data\items.json`, `data\sets.json` et les icônes `icons\<iconId>.png` ;
3. affiche ce qui a changé et propose de publier sur GitHub (commit + push).

Il ne fait que **lire** Jondo et le client : il peut tourner pendant que le serveur ou le jeu sont lancés.
Le rapport détaillé de la dernière synchro est dans `outils\WawaSync\rapport\derniere-synchro.txt`
(effets utilisés et leurs libellés, effets écartés, objets de nos ajouts).

Voir le site en local sans publier : `powershell -ExecutionPolicy Bypass -File outils\serveur-local.ps1`,
puis ouvrir <http://localhost:8131/>.

## Liste Excel des panoplies et objets

`dotnet run --project outils\ListesExcel -c Release` (depuis ce dossier) écrit
`D:\Dofus 3\WawaBuilder - Panoplies et objets.xlsx` à partir de ce que contient le builder (`data\`) :
onglet « Panoplies » (une ligne par panoplie, rangées par niveau = niveau de la pièce la plus haute),
« Items sans panoplie » (objets officiels hors armes, un type d'objet par colonne, lignes par niveau),
« Armes hors panoplie » (armes officielles, une ligne par arme) et « Items Wakfu » (nos objets 910001+,
un type d'objet par colonne, lignes par niveau). Le relancer après une synchro.
Option `--sortie <fichier.xlsx>` pour écrire ailleurs (fermer le fichier dans Excel avant).

### Retirer des objets en les marquant en rouge

Dans cet Excel, colorer en rouge (fond ou texte) ce qui doit quitter le builder, enregistrer, fermer Excel,
puis double-cliquer sur **`Appliquer-Rouges-Excel.cmd`**. Le script garde le fichier annoté dans
`D:\Dofus 3\Sauvegardes`, ajoute les marques à `outils\WawaSync\exclusions.json`, lance la synchro (qui propose
de publier) et régénère l'Excel. Ce qui compte :
- onglet « Panoplies » : ligne rouge (case Niveau, ID, Panoplie ou Nb pièces) = la panoplie et toutes ses
  pièces ; une case de pièce rouge seule = cette pièce ;
- onglets « Items sans panoplie » et « Items Wakfu » : case d'objet rouge = cet objet (retrouvé par nom, type
  et niveau, ou par l'id entre parenthèses) ; cases vides et colonne Niveau ignorées ;
- onglet « Armes hors panoplie » : ligne rouge = cette arme.
Un texte modifié dans une case n'est plus reconnu : il apparaît dans la liste « À vérifier » du script.
Pour voir sans rien écrire : `outils\ListesExcel\bin\ListesExcel.exe --rouges "<fichier.xlsx>"`.

## Ce que la synchro lit

| Source | Utilisé pour |
|---|---|
| `JondoEmu-main\bases\world.db` : `ItemTemplates`, `ItemEffects`, `Effects` | objets, niveaux, icônes, effets, conditions, stats d'armes |
| `world.db` : `RecipeIngredients` | recettes (bouton « Recette », Atelier) |
| `world.db` : `MonsterTemplates` (drops), `Monsters` | monstre qui lâche l'objet et taux (Atelier) |
| `world.db` : `SpellTemplates` | texte des effets spéciaux (Dofus, objets à sort) |
| `JondoEmu-main\datos\item_sets.json` | panoplies : pièces et bonus (ce que Jondo applique) |
| `JondoEmu-main\datos\item_types_*.json` + client `ItemTypesDataRoot` | type et emplacement de chaque objet |
| client `Content\I18n\fr.bin` | noms et libellés en français (Jondo ne contient que l'espagnol) |
| client `Content\Data\…itemsetsdataroot…` | noms des panoplies |
| client `Content\Picto\Items\item_assets_1x.bundle` | icônes 64 px |
| `WakfuImports\contenu\textes_fr.json` et `contenu\pictos\item_<id>_1x.bundle` | noms et icônes de nos ajouts (objets 910001+) |
| `WakfuImports\contenu\donnees\ItemSetsDataRoot.bundle` (table servie au jeu par le mod) | noms de nos panoplies (9001+), absentes de la table officielle du client |

## Règles de la synchro

- Point de départ : tout objet de Jondo dont le type est un équipement (amulettes, armes et outils,
  anneaux, ceintures, bottes, boucliers, coiffes, capes, familiers, montiliers, montures
  Dragodinde/Muldo/Volkorne, Dofus, trophées, prysmaradites). Les objets d'apparat, objets vivants,
  compagnons, costumes et certificats de monture ne sont pas des équipements et ne sont pas repris.
  Les listes d'exclusion du Builder 2.73 (recette obligatoire, ids > 30000, liste noire…) ne sont pas reprises.
- **Retraits par id** : `outils\WawaSync\exclusions.json` (avec le nom et la raison de chaque entrée) :
  - `panoplies` : panoplie retirée avec toutes ses pièces : les 19 panoplies de classe et la Panoplie
    Ankarton (2026-12-01), les 122 panoplies marquées en rouge dans l'Excel (2026-12-02) ;
  - `objets` : objets retirés un par un, même nos objets Wakfu : familiers MJ 6894 et 6895 (2026-12-01),
    838 objets et armes marqués en rouge dans l'Excel (2026-12-02), dont le Dofus Cacao sans sort (20833).
- **Retraits par règle** (code : `RaisonExclusion` dans `outils\WawaSync\Synchro.cs`, demandé le 2026-12-01) :
  - les objets qui ne donnent **aucun effet** (ni caractéristique, ni effet spécial) ;
  - les **armes sans caractéristique**, qui ne font que leurs dégâts d'arme (jets de dommages, vol, soin,
    poussée, retrait PA/PM) ;
  - **exception** : nos objets importés de Wakfu (ids 910001 et plus) ne sont pas touchés par ces deux
    règles tant que leurs effets ne sont pas définis.
- **Panoplies retirées** : celles de `exclusions.json` et celles qui n'ont plus aucune pièce dans le builder
  (les panoplies d'apparat, dont la « Panoplie d'appart de Bakara » au nom mal orthographié dans le jeu).
  La liste complète des objets et panoplies retirés, avec la raison, est dans le rapport de synchro.
- Libellés d'effets : texte français du client, ramené au vocabulaire du Builder 2.73 (jets d'armes entre
  parenthèses « (dommages Eau) », « Puissance (pièges) », « (dommages Meilleur élément) »…), car les calculs
  de l'interface reposent sur ces libellés.
- Panoplies : pièces et bonus de `item_sets.json` ; `bonuses[n-1]` = bonus avec n pièces.
- Les sorts de classe (`data\spells.json`) ne sont **pas** synchronisés pour l'instant.

## Différences avec le Builder 2.73

- Nom WawaBuilder ; clés de sauvegarde du navigateur `wawabuilder-…` (les builds du 2.73 et de WawaBuilder
  ne se mélangent pas, même hébergés sur le même domaine github.io).
- Emplacement Dofus : choix Dofus / Trophée / Prysmaradite (le 2.73 n'avait plus que les Dofus).
- Emplacement Familier : « Monture » = les montures Dofus 3 (types 331, 332, 333) au lieu de la plage
  d'icônes propre au 2.73.
- Icônes d'objets Dofus 3 (64 px) ; les images de l'interface qui portaient un numéro d'icône ont été
  déplacées dans `icons\ui\` (`degats-arme.png`, `monture.png`, `stasis.png`, `trophee.png`,
  `prysmaradite.png`) pour ne jamais entrer en collision avec une icône d'objet.

## Encore propre au 2.73 (à adapter plus tard si besoin)

Formules de stats de base, reliques de boss, prestige, coût des points de caractéristiques, runes Stasis et
forgemagie, montée des familiers avec le niveau du personnage, emplacements « Rune légendaire » et
« Artéfact » (vides avec Jondo), wiki Askawawa, classe Bellaphone, sorts de classe.
