# WawaBuilder

Builder d'équipements pour le serveur **Jondo** (Dofus 3, client 3.6.10.11).

C'est une copie complète du *Askawawa 2.73 Builder* (même interface, mêmes fonctions), devenue un projet
**indépendant** : rien n'est partagé avec le dépôt `Askawawa-2.73-Builder`, et les modifications de l'un ne
touchent jamais l'autre. Les équipements, panoplies et icônes, les sorts des classes et les sorts communs (avec
les deux lignées de chaque classe) et les pages de donjons du wiki viennent de Jondo ; le reste (compagnons, autres pages
du wiki, formules du 2.73) est pour l'instant la copie de ce qu'avait le Builder 2.73.

## Mettre à jour avec Jondo

Double-cliquer sur **`Synchroniser-Jondo.cmd`** (à la racine de ce dossier). Le script :

1. compile l'outil `outils\WawaSync` la première fois (SDK .NET 10 nécessaire) ;
2. relit Jondo et le client, puis réécrit `data\items.json`, `data\sets.json` et les icônes `icons\<iconId>.png`,
   puis les sorts : `data\spells.json` (classes et « Sorts communs »), `data\lignees.json` (les deux lignées
   de chaque classe : texte, sort ultime, sorts changés), `icons\spells\<iconId>.png` et `icons\lignees\<id>.png` ;
3. affiche ce qui a changé et propose de publier sur GitHub (commit + push).

Le wiki des donjons se met à jour à part (voir « Wiki des donjons » plus bas).

Il ne fait que **lire** Jondo et le client : il peut tourner pendant que le serveur ou le jeu sont lancés.
Le rapport détaillé de la dernière synchro est dans `outils\WawaSync\rapport\derniere-synchro.txt`
(effets utilisés et leurs libellés, effets écartés, objets de nos ajouts) et
`outils\WawaSync\rapport\derniere-synchro-sorts.txt` (sorts de chaque classe, effets écartés).
Options de `outils\WawaSync\bin\WawaSync.exe` : `--sans-sorts` (équipements seulement), `--seulement-sorts`.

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
| `world.db` : `RecipeIngredients` | recettes (gardées dans `items.json`, plus affichées depuis le 2026-12-30 : les recettes n'existent plus en jeu) |
| `Nos ajouts\donnees\drops.json` et `echanges.json`, par `Nos ajouts\outils\Generer-Drops-Builder.ps1` (à relancer à part, pas par la synchro) | `data\drops.json` : monstres, taux et succès requis, ou échange (Atelier) |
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
    838 objets et armes marqués en rouge dans l'Excel (2026-12-02), dont le Dofus Cacao sans sort (20833),
    34 familiers et montilier aux effets en double ou non gardés (2026-12-30).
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
- Sorts (code : `outils\WawaSync\Sorts.cs`, demandé le 2026-12-08) : ce qu'une classe a, c'est ce que Jondo
  lui donne (`datos\spell_variants.json` : une paire sort/variante par emplacement, race 19 = sorts communs ;
  une paire dont le nom commence par « [!] » n'est pas sortie et n'est pas reprise) ; nom, description et icône
  dans `SpellTemplates`, un grade par ligne de `SpellLevels`. Effets affichés = ceux que l'infobulle du client
  montre ; pièges et glyphes remplacés par ce que fait le sort déclenché ; le reste (états, invocations,
  téléportations…) en ligne de texte. Les numéros de classe du builder sont gardés (Forgelance 19, Shinra 20,
  Bellaphone 21, sorts communs -1) pour ne pas casser les builds enregistrés. Les sorts dont l'effet est codé
  dans le serveur (Shinra : Izanagi, Banshô Ten'in, Shinra Tensei) n'ont que leur description. Depuis le
  2026-12-09, Kawarimi affiche en plus l'état qu'il pose (« État Kawarimi (1 tour) ») : l'esquive à 30 % est
  dans le serveur, sa description la dit.

## Filtres de la recherche de panoplies (2027-01-01)

- Force, Intel, Chance, Agi, Multi, Crit, DoPou, Soin, Tank, RéCri, RéPou, Ret PM, Ret PA et Tacle suivent un **classement fait à la main** :
  `data\types-panoplies.json`, une ligne par panoplie (`id`, `name`, `types`). Il dit comment la panoplie se joue, pas quelles statistiques
  elle donne : une panoplie à 3 éléments peut n'être que « Multi », et une même panoplie peut être « Multi » et « Crit ». La synchro n'y touche pas.
- Une nouvelle panoplie n'apparaît sous aucun de ces filtres tant qu'elle n'a pas sa ligne dans ce fichier.
- « Bonus pano PA » et « Bonus pano PM » (un palier de bonus en donne) et « Invocation » (une pièce ou un palier de bonus en donne au moins 1)
  se calculent seuls (`computeSetFlags` dans `app.js`).

## Pages Drop, Familiers / Montiliers et Montures (2026-12-30)

Textes : `data\wiki.json`, partie `pages` (`drop`, `familiers`, `montures`), écrits à la main ; la synchro et `--wiki` ne les touchent pas.

- Les tableaux des familiers et des montiliers se remplissent tout seuls depuis `data\drops.json` : la ligne `{echanges:familier}` ou
  `{echanges:montilier}` du texte les place (`wikiExchangeTable` dans `app.js`). Relancer `Generer-Drops-Builder.ps1` suffit.
- Les taux, la prospection, les jauges et les chances de naissance sont écrits en clair dans les textes : à corriger quand changent
  `Nos ajouts\donnees\drops-regles.json` ou `elevage.json`.
- Niveau des familiers, montiliers et montures (refait en jeu le 2026-12-30) : la partie « III. Niveau » de la page Familiers vient de
  `Nos ajouts\donnees\familiers.json` (paliers par avis de recherche vaincus) ; à recopier à la main si les paliers changent.
- Niveau choisi dans le builder (2026-12-31) : sur l'emplacement Familier, une étoile remplace le crayon de la forgemagie et ouvre le
  menu 20, 30 ... 100 (100 par défaut). Un seul niveau pour tout le build, comme en jeu (le niveau suit le compte, pas l'objet) : il reste
  quand on change de familier, et la liste des familiers montre les bonus à ce niveau. Gardé dans les builds enregistrés et les liens
  (`petLevel`) ; un ancien build compte 100. Les bonus de chaque niveau sont dans `data\familiers.json`, calculés par le serveur compilé :
  `Nos ajouts\outils\niveaux-familiers` (à relancer quand un familier, un montilier ou une monture change dans `items.json`, ou quand
  `Nos ajouts\donnees\familiers.json` change ; il s'arrête en erreur si le niveau 100 n'est pas celui d'`items.json`).
- Bonus des montures (2027-01-01) : réglés dans `Nos ajouts\donnees\montures.json` ; après un changement, `Appliquer-Montures.ps1`, la synchro, puis `niveaux-familiers`.
- Statistiques permanentes (2026-12-31) : cliquer sur une des six cases « 100 » ouvre le menu 10, 20, 40, 60, 80, 100 ; le choix vaut pour
  les six caractéristiques (`permanentStat`, gardé dans les builds et les liens, 100 par défaut). Paliers : `PERMANENT_STAT_STEPS` dans
  `app.js`, à garder comme `Nos ajouts\donnees\stats-permanentes.json`.

## Page Avis de recherche (2026-12-30)

Les 81 avis du jeu sont dans `data\wiki.json`, partie `avis` (`name`, `monsterId`, `text`), écrits à la main ; la synchro et `--wiki` ne les touchent
pas. Icône : `icons\monsters\<monsterId>.png` (96 x 96). Pour les relire : `WawaSync.exe --avis <dossier>` (code : `outils\WawaSync\Avis.cs`)
écrit une fiche par avis : texte actuel, zone, sorts, comportement, invocations, puis chaque sort en détail (cible, condition, relance).
Lecture seule, 3 secondes, jamais pendant un `Installer.ps1`. Les 43 textes venus du 2.73 ont été comparés aux données de Dofus 3 ce jour-là.
« perd de la Vitalité et de la Puissance pour chaque monstre qui l'accompagne » = le sort 3641 (4003 et 4004 pour Ambi Guman et Gadoo) ;
Gein, Pantèroz et Mouchâme ne l'ont pas.

## Wiki des donjons

Les pages de donjons de `data\wiki.json` (rubrique « Donjons ») sont régénérées depuis Jondo par
`outils\WawaSync\bin\WawaSync.exe --sortie "D:\Dofus 3\WawaBuilder" --wiki` (code : `outils\WawaSync\Wiki.cs`,
demandé le 2026-12-08). `--essai` calcule sans rien écrire (les miniatures vont alors dans
`outils\WawaSync\rapport\icones-essai\`), `--relecture <dossier>` écrit en plus une fiche par page (ancien texte,
salles, sorts, comportements, sorts automatiques et invocations de chaque monstre) pour rédiger les mécaniques.
Dans ces fiches, « au bout de N tour(s) » est le délai d'un effet : il ne s'applique que N tours après avoir été
lancé, ou, sur une ligne à déclencheur, il n'est armé qu'au bout de ces N tours. Exemple : au grade 5, Cire Momore
tue tous les ennemis au bout de 24 tours. Ce délai n'était pas affiché avant le 2026-12-09 ; les textes ont été
revérifiés ce jour-là.
Autres options : `--salles <tsv>` (une autre sortie de l'outil salles-monstres), `--nos-ajouts <dossier>` (par
défaut `D:\Dofus 3\Nos ajouts`, pour les fiches des donjons Wakfu), `--sans-icones` (ne refait pas les miniatures).
Rapport : `outils\WawaSync\rapport\derniere-synchro-wiki.txt`.

Ce qui est **calculé** à chaque passage :
- les monstres de chaque donjon :
  - donjons officiels et La Source : ceux qui apparaissent vraiment dans les salles de Jondo, et leurs boss, lus dans
    `outils\WawaSync\wiki\salles-monstres.tsv`. Ce fichier est la sortie de l'outil
    `D:\Dofus 3\Nos ajouts\outils\salles-monstres`, qui fait tourner le code d'apparition des monstres du serveur
    compilé sur une copie de ses données. Les boss viennent de ce relevé : la table `Dungeons` de `world.db` ne sert
    qu'à compléter un donjon qui n'y a pas de boss, car le serveur ne la réécrit qu'à son démarrage (le 2026-12-09,
    elle avait encore les boss de Nowel inversés et les deux pages montraient les deux boss). Dernier calcul :
    2026-12-09 14:15, après l'installation de 14:14 (boss de la Caverne de Nowel et de la Maison du Papa Nowel remis à
    l'endroit : `Nos ajouts\donnees\corrections-donjons-jondo.json`), sur la disposition des donjons relue sur
    le builder (`Nos ajouts\donnees\donjons-officiels.json` : seulement les espèces d'origine de chaque donjon, une
    liste écrite par salle ; installée à 13:36, La Source à 13:41 ; serveur compilé à 10:00). Le fichier ne garde que
    les salles de Jondo : les lignes « hors salles de Jondo » (donjon -1), qu'ajoute la liste de cartes en plus du
    script de galerie, en sont retirées. Refait le 2026-12-15 à 01:03 (après une installation finie à 01:02 ; ligne de
    contrôle « 621 rooms composed at 8 (247 with their boss); 6 with nobody to put in. », celle du serveur) : seuls
    changements, la salle de la Caverne de Cire Momore (donjon 9151) et le Pinacle du Temple, où Zuhul est maintenant
    seul. Refait le 2026-12-28 à 23:20 (623 salles ; les six donjons de La Source ont leurs vraies familles ; Jondo a remis
    Émeraude et retiré les Koalaks du Repaire de Skeunk). Un relevé ou un `--wiki` lancé PENDANT une installation lit des fichiers à moitié réécrits (le 2026-12-15 :
    famille des Échos Hiératiques lue « Monstres ») : attendre la fin de `Installer.ps1`. **À refaire, puis
    `--wiki`, chaque fois que les donjons de Jondo changent.** Le serveur n'applique de cette disposition que les
    salles gardées, les listes par salle (`rosters`), les salles à monstre seul et les boss en plus : la liste
    `especes` n'est qu'indicative, d'où Trooll Apprivoisé et Kreuvète absents des Bworks.
    Recette (5 s, sans serveur ni réseau) : un dossier « bac » hors de Jondo avec des copies de `.jondo-root`,
    `datos\`, `content\`, `bases\world.db` et `bases\nos_ajouts_lignees.json` (jamais `auth.db`), `srv\` = copie de
    `D:\Dofus 3\Jondo-build\server` avec les fichiers `salles-monstres.*` de l'outil (`bin\`) à côté ; puis
    `dotnet <bac>\srv\salles-monstres.dll <bac> <sortie.tsv>`, et copier la sortie dans `wiki\salles-monstres.tsv` ;
  - donjons Wakfu : la fiche `Nos ajouts\donnees\donjons\<id> <nom>.json` (celle qu'installe `Installer.ps1`) :
    nom, niveau, boss et monstres des salles ;
  - Grozilla et Grasmera (4 pages) n'ont pas de salle dans Jondo : leurs boss sont repris des en-têtes de l'ancienne
    page. La Caverne de Cire Momore en a une depuis le 2026-12-14 (notre donjon 9151 : la salle officielle
    227280130, Cire Momore seul) ; la page « Songe de Mériana » a été retirée le 2026-12-09 ;
- la famille (`race` du monstre, nom du client), la ligne de capacités de chaque monstre et la « Présentation »
  des boss (dégâts mêlée/distance, poison, soin, invocation, boosts, malus, retraits PA/PM/PO, placement…),
  d'après les effets de ses sorts. Le grade décrit est le plus haut de ceux que Jondo fait apparaître : 1 à 5
  (`MaxGradesPerMonster`). Le 6e grade (« Aberration », états « (Songes) ») et les grades 6 à 10 de quelques
  boss n'apparaissent jamais en jeu. Un sort compte s'il est lancé à l'un de ces grades, au plus haut d'entre eux,
  car un grade peut perdre un sort : le Scarafeuille Immature n'invoque qu'aux grades 1 à 4. Le comportement
  décrit est celui du grade 5, ou du grade le plus haut qui en a un (correction du 2026-12-09 : 34 textes de
  mécanique avaient été écrits d'après le 6e grade) ;
- les miniatures `icons\monsters\<id>.png` de tous les monstres que montre le wiki (client
  `Picto\Monsters\monster_assets_2x.bundle`, nos monstres dans `WakfuImports\contenu\pictos`), réduites à 96 px ;
  celles que plus aucune page ne montre sont retirées.

Ce qui est **écrit à la main** :
- `outils\WawaSync\wiki\mecaniques.json` : la **mécanique** de chaque monstre (379 textes) et les textes de page
  (50 : généralités, mécanique de famille), rédigés le 2026-12-09 à partir des fiches de relecture, en vérifiant
  chaque monstre dans les données de Jondo (et, pour nos monstres 60001+, dans `wiki\doc-wakfu.tsv`, copie de leur
  ligne de « Donjon Wakfu.docx » ; fichier gardé en local, hors du dépôt public). Un comportement de monstre est un petit programme (états, seuils, sorts en
  chaîne) qu'une phrase automatique raconte mal. Les doutes des rédacteurs (lectures à vérifier en jeu,
  mécaniques 2.73 disparues des données, mécaniques d'après le document seulement) sont dans
  `wiki\remarques-redaction.md`. Les invocations n'ont pas de ligne : leur mécanique est dans celle de
  leur invocateur. Une mécanique qui commence par « - » s'affiche en liste sous « Mécanique : » ;
- `outils\WawaSync\wiki\donjons.json` :
  - `officiels` : réglages d'une page existante (donjons Jondo, boss et leur ordre, boss regroupés sous un titre
    comme « Blops Royaux », généralités, `bossEnPlus`, `monstresEnPlus`, `sansMonstres`) ;
  - `nouveaux` : pages ajoutées, refaites à chaque passage (marquées `"nouveau": true` dans `wiki.json`) : les 2
    donjons de La Source jusqu'au 2026-12-28, ses 6 depuis (212, 214, 216, 210, 218, 220, niveaux 30 à 180 ; `jondo` :
    donjon de Jondo), les 50 donjons Wakfu (`nosAjouts` : id de la fiche, cherchée aussi dans
    `Nos ajouts\donnees\en-attente\donjons` : 5 donjons y attendent leur nouvelle place et gardent leur page ;
    `famille` : nom de famille affiché ; depuis le 2026-12-16, aussi le Labowatoire de Womewo, fiche 9152, boss
    Grand Wabbit GM, famille officielle Wabbits mutants) et, depuis le 2026-12-09, les temples des 2 titans,
    Gargandyas et Zuhul (`boss` : le titan seul ; `titre` : le mot du titre de sa partie, « Titan » au lieu de
    « Boss »). Depuis le 2026-12-29, aussi les quatre donjons du Gouffre du Gigalodon (fiches 9153 à 9156, sans défi ni
    succès) ;
  - `monstres` et `pages` : corrections à la main, qui passent par-dessus `mecaniques.json`.
Le rapport liste les monstres qui ont un comportement mais pas de texte (comportements de challenge, purement
visuels ou illisibles : voir `remarques-redaction.md`). Le champ `succes` des pages officielles est gardé tel
quel. Celui d'une nouvelle page vient de son entrée `nouveaux` (champ `succes`, vide sinon) : depuis le 2026-12-16,
toutes les nouvelles pages en ont un (les 50 donjons Wakfu, le Labowatoire de Womewo, La Source, Osavora, Zuhul),
sauf le Temple de Gargandyas, qui n'a ni défi ni succès chez nous. Il est écrit par
`D:\Dofus 3\Nos ajouts\outils\Wiki-Succes-Donjons.ps1` (`-Essai` pour voir sans écrire) d'après les défis et succès
installés dans Jondo (`datos\retos_3.6.10.10.json`, `datos\achievements_3.6.10.10.json` : un succès de défi demande
« EH>défi ») : une ligne par succès lié à un défi, dans l'ordre du jeu, « {c:gold|Nom du succès} : description du
défi », et le nom du défi entre guillemets quand il n'est pas celui du succès (défis Spéciaux ; succès de La Source et
de Zuhul que l'import 3.8 a reliés à un défi officiel). À relancer, puis `--wiki`, quand ces défis changent. Plus de colonne Stasis depuis le 2026-12-09 (pas de mécanique Stasis
propre à chaque donjon) : les pages n'ont plus de champ `stasis`, WawaSync n'en écrit plus. La Stasis des donjons
arrivée en jeu le 2026-12-14 (4 Stasis à la Wakfu, les mêmes pour tous les donjons) est décrite dans l'onglet
« Stasis » (voir « Page Stasis du wiki »). Le 2026-12-09,
la page « Songe de Mériana » (seule page de Songe) a été retirée de `wiki.json` : WawaSync ne la remet pas, il ne
refait que les pages déjà présentes et les `nouveaux`.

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

Formules de stats de base, coût des points de caractéristiques, emplacements
« Rune légendaire » et « Artéfact » (vides avec Jondo), pages du wiki autres que les donjons, la Forgemagie et la
Stasis (Présentation du serveur, Avis de recherche, Anomalie Temporelle, Songe), et les succès des donjons.

Retiré le 2026-12-13 (demande de l'utilisateur) : la montée des effets des familiers et montiliers avec le
niveau du personnage (formule du serveur 2.73, que Jondo n'a pas) ; un familier affiche et compte ses effets
comme les autres objets. (Depuis le 2026-12-31, l'étoile de l'emplacement choisit le niveau du familier lui-même, voir plus haut.)

Retiré le 2026-12-09 (demandes de l'utilisateur) : les sections « Reliques de boss » et « Prestige » de la
colonne des statistiques du builder (les builds et liens enregistrés avec leurs champs `parchotage` et
`prestige` se chargent toujours, ces champs sont ignorés) ; les onglets « Boss Ultime » (avec ses compagnons :
`data\companions.json`, `icons\companions\`), « Relique de donjon » et « Prestige » du wiki ; la colonne Stasis
des pages de donjons. L'onglet « Stasis » du wiki est resté ; il a été réécrit le 2026-12-15 d'après le jeu (voir
« Page Stasis du wiki »).

## Forgemagie (depuis le 2026-12-15)

Le panneau d'un objet suit la refonte du jeu (Jondo, `Nos ajouts\donnees\forgemagie.json`) : Rareté (Potentiel max
par niveau, le builder suppose l'objet rempli par sacrifices), runes à 100 % (coût = gain × poids, maximum par
objet), Ga Pa / Ga Pme seules sur l'objet, pas d'exo PA / PM / PO / Invocation sur un objet qui a déjà ce bonus ou son
malus ni deux exos du même type portés, orbe (retire les runes), potions d'élément sur les armes (lignes Neutre
converties, aussi dans « Dégâts arme »). Tables `FM_*` d'`app.js` : les garder égales à `forgemagie.json`.
La forgemagie enregistrée avant (effets 2.73, runes Stasis) reste listée pour être retirée, mais ne compte plus.

## Page Donjon du wiki : une colonne par tranche Stasis (depuis le 2026-12-30)

Demande du 2026-12-30 : 8 colonnes, 30, 60, 90, 120, 150, 180, 199 et 200, au lieu des 5 colonnes par niveau. `WawaSync --wiki`
écrit le champ `tranche` de chaque donjon de `data\wiki.json` avec la règle du serveur (`Nos ajouts\donnees\stasis.json` : tranche du
donjon, sinon celle de son boss, sinon celle juste au-dessus de son niveau) ; à relancer quand `stasis.json` change. Dans une colonne :
ordre des niveaux. Affichage : `WIKI_DUNGEON_TRANCHES` dans `app.js`, `.wiki-dungeon-grid` dans `styles.css` (4 colonnes sous
1200 px, 2 sous 700 px).
Menu au survol (2026-12-30) : « Donjon » du menu Wiki déroule Donjon 30 à Donjon 200 et « Tous les donjons ». `#wiki/donjon/30` = la page d'une
seule tranche ; `#wiki/donjon` = les 8 colonnes, dont chaque titre « Tranche » ouvre la page de sa tranche. Sans souris, un premier appui déroule, un second ouvre la page de tous.
Quand le jeu a le donjon, la tranche part du niveau du jeu, pas de celui de la page (Grozilla et Grasmera : 100 et 200 en jeu) ;
leurs tranches 90 et 199 sont écrites dans `stasis.json` (demande du 2026-12-30).
Super boss et titans (2026-12-30) : `WawaSync --wiki` écrit `special` (`super-boss` = famille « Gardiens solitaires », `titan` =
pages au titre Titan), et `app.js` en fait une grosse carte : centrée sous tous les donjons classiques de la page d'une tranche (jamais
au milieu de la liste), en fin de colonne dans « Tous les donjons ». Leurs grandes images : `icons\monsters\grand`. Une image à nous passe avant celle du jeu si elle
est dans `outils\WawaSync\wiki\images-monstres` (+ `grand`) : Zuhul en corps entier, l'image du jeu ne montre que son masque.

## Page Stasis du wiki (depuis le 2026-12-15)

Demande du 2026-12-15 : réécrire la partie Stasis du wiki pour qu'elle corresponde au jeu. Le texte
(`data\wiki.json`, `pages.stasis.text`, écrit à la main : WawaSync n'y touche pas) décrit la Stasis des donjons et le
niveau choisi de Jondo (Nos ajouts : `donnees\stasis.json`, accroches 30 et 31, mod WakfuImports 0.9.26) : fenêtre
Stasis chez le gardien, 4 Stasis (PV et dommages des monstres, gains, gains en niveau modulé), niveau modulé, record et
reprise, niveau choisi, XP compensée, ensembles à niveau, tranches des donjons. Le tableau des tranches donne chaque
page de donjon du wiki avec la tranche que le serveur lui donne (`Stasis.TrancheDe` : tableau de `stasis.json`, sinon
`tranchesParBoss`, sinon la tranche juste au-dessus du niveau du donjon dans la table `Dungeons`), avec les noms des
pages (5 fautes corrigées : Scarafeuilles, Gelaxième Dimension, Épreuve, Épave, Chalœil). Le Temple de Gargandyas n'y est
pas : aucun donjon de Jondo. **À refaire quand `stasis.json` change**
(valeurs, tranches, niveaux). Les icônes `icons\ui\stasis-1.png` et `stasis-2.png` (Stasis 1 et 2 du 2.73) ont été
retirées ; `icons\ui\stasis.png` ne sert plus (l'atelier lit `data\drops.json` depuis le 2026-12-30).
