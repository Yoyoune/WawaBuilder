"use strict";

// Empty-slot placeholders are greyed-out versions of a real item's icon (see
// tools/Builder/wwwroot/icons/slot-placeholders), not emoji - picked to be
// visually representative of their slot: coiffe=Coiffe de la Reine des Voleurs,
// cape=Cape des Justiciers, amulette=Amulette du Kam Assutra, anneau=Anneau
// Aimgéroks, ceinture=Sangle Ouare, bottes=Bottes du Sinistrofu, arme=Épée
// Maudite du Saigneur Guerrier, bouclier=Quatre-feuilles, familier=Bouloute,
// dofus=Dofus Pourpre.
const UI_SLOTS = [
  { id: "coiffe", label: "Coiffe", dataSlot: "coiffe", icon: "icons/slot-placeholders/coiffe.png" },
  { id: "cape", label: "Cape", dataSlot: "cape", icon: "icons/slot-placeholders/cape.png" },
  { id: "amulette", label: "Amulette", dataSlot: "amulette", icon: "icons/slot-placeholders/amulette.png" },
  { id: "arme", label: "Arme", dataSlot: "arme", icon: "icons/slot-placeholders/arme.png" },
  { id: "bouclier", label: "Bouclier", dataSlot: "bouclier", icon: "icons/slot-placeholders/bouclier.png" },
  { id: "anneau1", label: "Anneau", dataSlot: "anneau", icon: "icons/slot-placeholders/anneau.png" },
  { id: "anneau2", label: "Anneau", dataSlot: "anneau", icon: "icons/slot-placeholders/anneau.png" },
  { id: "ceinture", label: "Ceinture", dataSlot: "ceinture", icon: "icons/slot-placeholders/ceinture.png" },
  { id: "bottes", label: "Bottes", dataSlot: "bottes", icon: "icons/slot-placeholders/bottes.png" },
  { id: "familier", label: "Familier", dataSlot: "familier", icon: "icons/slot-placeholders/familier.png" },
  // 2026-12-14: the two Artéfact Légendaire slots (the game's old Compagnon and Consommable de combat slots, 28 and 31),
  // in place of the 2.73 legendary rune and Artéfact slots; placeholders = the game's own star and prism icons, greyed.
  { id: "artefactLeg1", label: "Artéfact Légendaire 1", dataSlot: "artefactLegendaire1", icon: "icons/slot-placeholders/artefact-legendaire-1.png", small: true },
  { id: "artefactLeg2", label: "Artéfact Légendaire 2", dataSlot: "artefactLegendaire2", icon: "icons/slot-placeholders/artefact-legendaire-2.png", small: true },
  { id: "dofus1", label: "Dofus", dataSlot: "dofus", icon: "icons/slot-placeholders/dofus.png", group: "dofus" },
  { id: "dofus2", label: "Dofus", dataSlot: "dofus", icon: "icons/slot-placeholders/dofus.png", group: "dofus" },
  { id: "dofus3", label: "Dofus", dataSlot: "dofus", icon: "icons/slot-placeholders/dofus.png", group: "dofus" },
  { id: "dofus4", label: "Dofus", dataSlot: "dofus", icon: "icons/slot-placeholders/dofus.png", group: "dofus" },
  { id: "dofus5", label: "Dofus", dataSlot: "dofus", icon: "icons/slot-placeholders/dofus.png", group: "dofus" },
  { id: "dofus6", label: "Dofus", dataSlot: "dofus", icon: "icons/slot-placeholders/dofus.png", group: "dofus" },
];

// Server-specific base-stat formulas (Game/Actors/Stats/StatsFields.cs:227-247).
// Not vanilla Dofus values - this server is rebalanced.
const PARCHOTAGE_STATS = ["Force", "Intelligence", "Chance", "Agilité", "Vitalité", "Sagesse"];
// Permanent statistics of the server, in each of the 6 characteristics (apart from the points spent): 10 to 100 for the whole account,
// by the level achievements (presentation page). One step for the whole build, picked by clicking the box before any of the 6 inputs.
const PERMANENT_STAT_STEPS = [10, 20, 40, 60, 80, 100];
const PERMANENT_STAT_NAMES = { 10: "Débutant", 20: "Novice", 40: "Initié", 60: "Poussin", 80: "Benjamin", 100: "Minime" };
const PERMANENT_STAT_DEFAULT = 100;
/** Level of a familier, montilier or mount when nothing is chosen (the maximum, the values of items.json). */
const PET_LEVEL_DEFAULT = 100;

// 2026-08-31: familiers/dragodindes have no crafting recipe (Recipes.d2o/`recipes` table) -
// they're obtained via the Astrub exchange NPC's trade dialog instead (npcs_actions.Id=20002,
// Type="Exchange", NpcExchangeAction.cs: Parameter0=ItemsToTakeCSV, Parameter1=
// ItemsToReceiveCSV, "|"-separated groups positionally paired). Generated straight from that
// row (154/154 groups matched cleanly, every ingredient id resolved) rather than hand-typed,
// so it can't drift from what the in-game NPC actually asks for. familiarItemId -> [[ingredientItemId, quantity, name, iconId], ...] (name/iconId baked in server-side, same as item.recipe - these ingredient ids are plain crafting resources, not in items.json's own item list).
// Currently unused: the Atelier panel no longer shows a recipe/exchange-cost breakdown (2026-10-02).

const FAMILIAR_EXCHANGES = {
  12177: [[388,5,"Poils d'Arakne Malade",54060], [2491,5,"Œil d'Arakmuté",109516]],
  7708: [[6897,20,"Plume de Piou Bleu",53114], [287,50,"Graine de Sésame",58003]],
  7709: [[6902,20,"Plume de Piou Jaune",53118], [287,50,"Graine de Sésame",58003]],
  7710: [[6903,20,"Plume de Piou Rose",53119], [287,50,"Graine de Sésame",58003]],
  7711: [[6900,20,"Plume de Piou Rouge",53117], [287,50,"Graine de Sésame",58003]],
  7712: [[6899,20,"Plume de Piou Vert",53116], [287,50,"Graine de Sésame",58003]],
  7713: [[6898,20,"Plume de Piou Violet",53115], [287,50,"Graine de Sésame",58003]],
  13099: [[8680,20,"Écaille poisseuse",59626], [13727,20,"Crème à bronzer",15814]],
  7704: [[394,7,"Noisette",58066], [653,2,"Étoffe d'Écurouille",55661]],
  8151: [[384,20,"Laine de Bouftou",57056]],
  9594: [[884,20,"Cuir de Bouftou Noir",56016]],
  8000: [[3001,20,"Épaulette de Bwork",15647]],
  8154: [[2294,5,"Viscères de Scarafeuille",15445]],
  12994: [[2583,7,"Œil de Raul Mops",109589], [8681,2,"Peau de Raul Mops",59627]],
  13661: [[16001,20,"Antennes de Vilinsekt",164049]],
  17028: [[2565,5,"Rondelle de Bois",15575]],
  2074: [[2651,5,"Ver de Feu",15627], [415,10,"Plume du Kwak de Flamme",53111]],
  2075: [[2650,5,"Ver d'Eau",15626], [414,10,"Plume du Kwak de Glace",53112]],
  2077: [[2649,5,"Ver de Terre",15625], [1141,10,"Plume du Kwak de Terre",53223]],
  2076: [[2652,5,"Ver d'Air",15628], [416,10,"Plume du Kwak de Vent",53113]],
  14854: [[2074,1,"Bwak de Feu",18003], [2651,5,"Ver de Feu",15627], [415,10,"Plume du Kwak de Flamme",53111]],
  14838: [[2075,1,"Bwak d'Eau",18002], [2650,5,"Ver d'Eau",15626], [414,10,"Plume du Kwak de Glace",53112]],
  14848: [[2077,1,"Bwak de Terre",18005], [2649,5,"Ver de Terre",15625], [1141,10,"Plume du Kwak de Terre",53223]],
  14833: [[2076,1,"Bwak d'Air",18004], [2652,5,"Ver d'Air",15628], [416,10,"Plume du Kwak de Vent",53113]],
  14827: [[2074,1,"Bwak de Feu",18003], [2075,1,"Bwak d'Eau",18002], [2077,1,"Bwak de Terre",18005], [2076,1,"Bwak d'Air",18004], [12016,20,"Plume du Kwakwa",53649]],
  12133: [[7273,10,"Peau de Cooleuvre",59041]],
  13667: [[16210,10,"Racine de Bulbig Brozeur",98673]],
  7706: [[370,1,"Gelée Bleutée Royale",110407], [2437,1,"Gelée Citron Royale",110491], [2242,1,"Gelée Fraise Royale",110409], [2241,1,"Gelée Menthe Royale",110408]],
  15469: [[11696,3,"Cagoule du Kanniboul Ebil",15784]],
  7415: [[2502,10,"Papatte de Croc Gland",103526]],
  9623: [[6738,3,"Crâne de Chef Crocodaille",47637], [1664,10,"Dent de Crocodaille",47234]],
  14433: [[648,10,"Aile de Bourdard",104750]],
  16276: [[7904,50,"Fleur de Kaliptus",35001]],
  8561: [[7223,3,"Artefact Pandawushu Air",50105], [7222,3,"Artefact Pandawushu Eau",50104], [7225,3,"Artefact Pandawushu Feu",50107], [7224,3,"Artefact Pandawushu Terre",50106]],
  16269: [[7278,3,"Poils de Kitsou Nakwa",54559]],
  15607: [[18366,10,"Sable Fin",48691]],
  15133: [[372,15,"Bandeau du Black Tiwabbit",15029]],
  9619: [[14460,15,"Branche de Tiwabbit Kiafin",38681]],
  1748: [[2288,15,"Patte de Wabbit",103440]],
  7891: [[8397,20,"Poil du Wa Wabbit",54667]],
  10863: [[16180,20,"Soie Baveuse",164060]],
  15249: [[15182,1,"Kamatrix",15881]],
  12982: [[11475,15,"Eau calme",15778]],
  19139: [[13335,20,"Rouflaquettes d'Halouine",54015]],
  18626: [[2578,10,"Œil de Cocholou",109584]],
  1711: [[439,10,"Canine de Mergranlou",47106]],
  6717: [[440,5,"Griffe de Muloubard",15107]],
  13000: [[2577,20,"Scalp de Meulou",15583]],
  11012: [[291,10,"Poils de Mulounoké",54008]],
  6716: [[8383,20,"Peau de Moon",59613]],
  7892: [[14518,20,"Chaussette trouée de Dramak",164025]],
  12975: [[12845,20,"Flocon de Neige",153007]],
  13679: [[8741,5,"Bec du Kido",47022]],
  16295: [[13167,20,"Plume du Rasboul Majeur",53650]],
  17023: [[17609,20,"Patte de Pupuce",103726]],
  11765: [[17614,10,"Glande du Pounicheur",164086]],
  7703: [[2527,3,"Clakoss",15558]],
  19291: [[8485,20,"Étoffe de Rat Noir",55725]],
  19286: [[8486,20,"Étoffe de Rat Blanc",55726]],
  10802: [[8367,20,"Peau de Crocabulia",59612]],
  9624: [[8368,5,"Dent de Crocabulia",47653]],
  7519: [[8365,5,"Corne brisée de Crocabulia",47652]],
  11858: [[13724,20,"Patte de Tofu Dodu",103717]],
  10865: [[2247,20,"Plume de Tofu Royal",53413]],
  7522: [[840,20,"Poils du Minotoror",54201]],
  12988: [[14951,2,"Corne de Scaratos",15857]],
  14545: [[14479,40,"Cawotte Transgénique",68013]],
  10544: [[9389,5,"Feuille de Blop Multicolore Royal",36014], [9388,5,"Feuille de Blop Royal",36013]],
  15978: [[15727,20,"Pixel de Fraktale",15907]],
  7911: [[8405,20,"Poil de Skeunk",54669]],
  11950: [[11249,5,"Étoffe de Kaniglou",55730]],
  11777: [[11239,5,"Gland de l'Écumouth",58068]],
  8677: [[20939,15,"Cœur du Croqueleur",51501]],
  13603: [[8357,8,"Corne de Gliglibido",47649]],
  13465: [[8364,8,"Lanière en cuir de Gliglitch",15744]],
  7707: [[2510,8,"Estomac de Gliglidoudur",15532]],
  8211: [[11225,15,"Peau de Mansobèse",59049]],
  11015: [[11233,15,"Œuf du Mansot Royal",105643]],
  6604: [[11232,20,"Plume du Mansot Royal",53647]],
  11013: [[11233,3,"Œuf du Mansot Royal",105643]],
  11104: [[11232,10,"Plume du Mansot Royal",53647], [11233,1,"Œuf du Mansot Royal",105643]],
  10657: [[13166,20,"Calice du Tynril",35637]],
  10866: [[8916,5,"Ambre du Tynril",50715]],
  11011: [[8777,20,"Pistil du Tynril",36007]],
  6978: [[8380,5,"Étoffe de Péki",55721]],
  8155: [[7294,15,"Poils de Yokai Firefoux",54204]],
  7705: [[7301,15,"Peau de Léopardo",59036]],
  8153: [[6490,5,"Ambre du Chêne Mou",50669], [8496,5,"Racine d'Abraknyde Ancestral",98668]],
  7714: [[8487,3,"Étoffe de Sphincter Cell",55727]],
  7518: [[7406,2,"Os de Fantôme Pandore",47005]],
  13230: [[12467,20,"Épine Dorsale de Grozilla",59050]],
  12541: [[12468,5,"Bézoard Ardent de Grozilla",50714]],
  15254: [[15171,20,"Griffe de Phorrêveur",15870]],
  15243: [[15170,20,"Défense du Phossile",15869]],
  1728: [[17620,20,"Moustache de Ush",164087]],
  9617: [[17620,10,"Moustache de Ush",164087], [17567,10,"Biscuit de chance",164085]],
  6718: [[17618,20,"Oreille de Chargus",106641]],
  7524: [[17617,20,"Collier de Chakichan",15030]],
  7523: [[17615,20,"Queue de Chasquatch",65768]],
  15110: [[17619,20,"Dent de Chakaroze",47850]],
  17700: [[17616,20,"Poil de Chacrebleu",54705]],
  7414: [[17567,15,"Biscuit de chance",164085]],
  10985: [[11341,20,"Laine de Tengu Givrefoux",57659]],
  11783: [[11884,20,"Cuir de Fuji Givrefoux",56661]],
  13673: [[8793,5,"Coquille du Kaskargo",111004], [8832,25,"Bave du Kaskargo",15006]],
  11771: [[11333,20,"Scorie d'Obsidiantre",51492]],
  9620: [[8408,2,"Sabot du Minotot",47754]],
  13182: [[13168,20,"Ethmoïde du Minotot",47694]],
  11955: [[11895,20,"Patte de Korriandre",103580]],
  12963: [[20668,5,"Flocon de Neige Doré",153015]],
  10864: [[9280,20,"Épine d'Ougah",15040]],
  9785: [[14927,10,"Symbole des Obscuranti",15860]],
  11971: [[11943,20,"Queue de Glourséleste",65761]],
  11966: [[11931,20,"Griffe de Kolosso",47683]],
  17511: [[18734,20,"Poils du Comte Razof",15961]],
  12009: [[15176,20,"Joyau de la couronne du roi Nidas",15875]],
  10107: [[19068,20,"Pic d'Anerice",164137]],
  11014: [[19074,5,"Goulobule rouge",164139]],
  10106: [[19068,10,"Pic d'Anerice",164137], [19074,2,"Goulobule rouge",164139]],
  17379: [[17976,20,"Poil de Meno",54707]],
  13071: [[14795,50,"Pile Steamer",15839]],
  17813: [[17982,20,"Dentier de Dantinéa",47854]],
  7520: [[19969,20,"Epaulette de Dazak Martegel",25162]],
  17795: [[15445,20,"Broderie de la Reine des Voleurs",59643]],
  16116: [[19237,20,"Plume d'Ilyzaelle",15991]],
  8693: [[18542,20,"Cheveux de Tal Kasha",54711]],
  17833: [[17641,3,"Cheveu d'Atcham",54706]],
  18088: [[17626,20,"Dé du Chalœil",164090]],
  19044: [[15715,20,"Aile de Vortex",15895]],
  19531: [[19404,20,"Cervelle de Solar",182019]],
  16122: [[19411,20,"Queue de Bethel Akarna",65772]],
  30300: [[11221,10,"Laine du Royalmouth",57213]],
  30249: [[13169,10,"Triquetrum du Maître Pandore",47693]],
  30299: [[8405,10,"Poil de Skeunk",54669]],
  30449: [[7283,10,"Peau de Tanukouï San",59002]],
  30294: [[15065,10,"Paire de boules de Haute Truche",164038]],
  30295: [[15457,10,"Cœur du Capitaine Ekarlatte",15891]],
  30296: [[11321,10,"Poil de Ben le Ripate",54679]],
  30297: [[18383,10,"Picot d'El Piko",47856]],
  30302: [[15039,20,"Poils de Kanigroula",54698]],
  30250: [[18568,20,"Œil du Père Ver",109616]],
  30251: [[15721,20,"Corne de XLII",15901]],
  30117: [[18543,10,"Scarabée Chrysonéfritin",15954]],
  30118: [[19968,10,"Chope de Bière",37002]],
  30119: [[19405,10,"Sang de Calciné",12771]],
  30120: [[19412,10,"Coquille de Submergé",111756]],
  30292: [[17989,20,"Aile de Larve de Koutoulou",104749]],
  30293: [[17988,10,"Pierre Angulaire",51499]],
  30255: [[17981,10,"Peau de Trithon",59651]],
  30253: [[17974,10,"Parasite Aquatique",15936]],
  30252: [[17989,10,"Aile de Larve de Koutoulou",104749], [17988,5,"Pierre Angulaire",51499]],
  30254: [[17976,10,"Poil de Meno",54707], [17974,5,"Parasite Aquatique",15936]],
  30301: [[17982,10,"Dentier de Dantinéa",47854], [17981,5,"Peau de Trithon",59651]],
  30298: [[14864,20,"Barbe de Merkator",54696]],
};


// WawaBuilder (Jondo / Dofus 3 data, synced by outils/WawaSync): every equipment Jondo has is
// exported, minus the exclusions: trophées (2026-12-15) and Prysmaradites (2026-12-29) are out, so the dofus slot
// holds only Dofus and opens their list directly, without a category picker.
// Familier slot: "Tous" (the whole slot), "Familier" (type 18), "Montilier" (type 121) and "Monture" (Dofus 3 mounts are
// items: Dragodinde 331, Muldo 332, Volkorne 333).
const SLOT_CATEGORY_CHOICES = {
  familier: [
    { key: "familier", label: "Familier", icon: "icons/18147.png" }, // Molosk
    { key: "montilier", label: "Montilier", icon: "icons/ui/montilier.png" },
    { key: "monture", label: "Monture", icon: "icons/ui/monture.png" },
    { key: "familiersTous", label: "Tous", icons: ["icons/18147.png", "icons/ui/montilier.png", "icons/ui/monture.png"] },
  ],
};
const CATEGORY_LABELS = {
  familier: "Familier",
  montilier: "Montilier",
  monture: "Monture",
  familiersTous: "Familiers, montiliers et montures",
  dofus: "Dofus",
  trophee: "Trophée",
  prysmaradite: "Prysmaradite",
  artefactLegendaire1: "Artéfacts Légendaires 1",
  artefactLegendaire2: "Artéfacts Légendaires 2",
};
// Item type ids (superType 13, shared with real Dofus 23).
const TROPHEE_TYPE_ID = 151;
const PRYSMARADITE_TYPE_ID = 217;

// Dofus 3 mounts are equipment items of their own types (Jondo ItemTemplates): Dragodinde,
// Muldo, Volkorne. They share the familier slot (one pet OR one mount).
const MONTURE_TYPE_IDS = new Set([331, 332, 333]);
function isMonture(item) {
  return MONTURE_TYPE_IDS.has(item.typeId);
}
const MONTILIER_TYPE_ID = 121;
function isMontilier(item) {
  return item.typeId === MONTILIER_TYPE_ID;
}

/** Dofus slot sub-category of an item: "trophee", "prysmaradite" or "dofus". */
function dofusCategory(item) {
  if (item.typeId === TROPHEE_TYPE_ID) return "trophee";
  if (item.typeId === PRYSMARADITE_TYPE_ID) return "prysmaradite";
  return "dofus";
}

/** " (id)" when the "ID" topbar toggle is on, "" otherwise - append to any item/panoplie/sort name. */
function idSuffix(id) {
  return showIds ? ` (${id})` : "";
}

function itemMatchesCategory(item, category) {
  if (category === "trophee" || category === "prysmaradite" || category === "dofus") return item.slot === "dofus" && dofusCategory(item) === category;
  if (category === "familiersTous") return item.slot === "familier";
  if (category === "monture") return item.slot === "familier" && isMonture(item);
  if (category === "montilier") return item.slot === "familier" && isMontilier(item);
  if (category === "familier") return item.slot === "familier" && !isMonture(item) && !isMontilier(item);
  return item.slot === category;
}

// Dragodinde shares the "familier" paperdoll slot in-game, but has its own item.slot
// value so it can be filtered separately in the browser (see SLOT_CATEGORY_CHOICES).
/** Pieces of a set that can be worn together: one per slot, except rings (2) and dofus (6). Two belts + a cape
 * (Panoplie des Savanastraux) = 2. Bonus tiers above it can never be reached: they are not shown when empty. */
/** Tie-break of the level sorts: same level -> alphabetical (French collation), not the id order. */
function byName(a, b) {
  return (a.name || "").localeCompare(b.name || "", "fr", { sensitivity: "base" });
}

function maxWearableSetPieces(set) {
  const bySlot = new Map();
  for (const id of set.itemIds || []) {
    const it = ITEMS_BY_ID.get(id);
    const slot = it ? it.slot : `?${id}`;
    bySlot.set(slot, (bySlot.get(slot) || 0) + 1);
  }
  let n = 0;
  for (const [slot, c] of bySlot) n += Math.min(c, slot === "anneau" ? 2 : slot === "dofus" ? 6 : 1);
  return n;
}

function dataSlotForItem(item) {
  return item.slot === "dragodinde" ? "familier" : item.slot;
}

// Fixed display order for "Statistiques totales" (not sorted by value). Anything not
// listed here falls back to the end, alphabetically, so a new/unrecognized effect label
// still shows up instead of being silently dropped.
const STAT_ORDER = [
  "PA", "PM", "Portée", "Invocations",
  "Vitalité", "Sagesse", "Chance", "Intelligence", "Agilité", "Force", "Puissance",
  // Raw weapon damage/steal rolls (parenthesized labels, Category=2 in the game data) -
  // logically come before bonus damage since they're the weapon's base hit.
  "(dommages Terre)", "(dommages Feu)", "(dommages Eau)", "(dommages Air)", "(dommages Neutre)",
  "(vol Terre)", "(vol Feu)", "(vol Eau)", "(vol Air)", "(vol Neutre)", "(PV rendus)", "(Retrait PA)",
  "Dommages", "Dommages Terre", "Dommages Feu", "Dommages Eau", "Dommages Air", "Dommages Neutre",
  "Dommages Critiques", "Dommages Poussée", "Dommages Pièges", "Puissance (pièges)",
  "% Dommages mêlée", "% Dommages distance", "% Dommages d'armes", "% Dommages aux sorts",
  "% Critique",
  "% Résistance Terre", "% Résistance Feu", "% Résistance Eau", "% Résistance Air", "% Résistance Neutre",
  "% Résistance mêlée", "% Résistance distance",
  "Résistance Terre", "Résistance Feu", "Résistance Eau", "Résistance Air", "Résistance Neutre",
  "Résistance Critiques", "Résistance Poussée",
  "Initiative", "Prospection", "Fuite", "Tacle",
  "Esquive PA", "Esquive PM", "Retrait PA", "Retrait PM",
  "Soins", "Pods",
];

// The icon of each statistic is the game's own (2026-12-31 user request): icons/effets/<key>.png are the pictures the
// Dofus 3 client writes in its texts, and data/icones.json says which one it gives to each effect id (GAME_ICONS).
// Both come from "WawaSync --icones-jeu". A name with no effect id (Statistiques totales, spell parameters...) uses this
// table, which follows the same pairs.
let GAME_ICONS = {};
const ELEMENT_ICON_KEYS = { "Terre": "terre", "Feu": "feu", "Eau": "eau", "Air": "air", "Neutre": "neutre", "Meilleur élément": "multiElement" };
const STAT_ICON_KEYS = {
  "PA": "pa", "PM": "pm", "Portée": "po", "Invocations": "invocation",
  "Vitalité": "pv", "% Vitalité": "pv", "% PV": "pv", "Sagesse": "sagesse",
  "Force": "terre", "Intelligence": "feu", "Chance": "eau", "Agilité": "air", "Puissance": "puissance",
  "Dommages": "dommages", "(dommages)": "dommages", "Dommages Critiques": "dmgCritique", "Dommages Poussée": "dmgPoussee",
  "Dommages Pièges": "piege", "Puissance (pièges)": "piegePuissance", "Dommages Renvoyés": "renvoi",
  "% Dommages mêlée": "dmgMelee", "% Dommages distance": "dmgDistance", "% Dommages d'armes": "dmgArme",
  "% Dommages aux sorts": "dmgSort", "Puissance Armes": "dmgArme", "% Critique": "critique",
  "Résistance Critiques": "resCrit", "Résistance Poussée": "resPoussee",
  "% Résistance": "resMultiElement", "% Résistance mêlée": "resMelee", "% Résistance distance": "resDistance",
  "% Résistance aux sorts": "resSort", "% Résistance aux armes": "resArme",
  "Initiative": "initiative", "Prospection": "pp", "Pods": "pod", "Fuite": "fuite", "Tacle": "tacle",
  "Esquive PA": "esquivePA", "Esquive PM": "esquivePM", "Retrait PA": "retraitPA", "Retrait PM": "retraitPM",
  "(Retrait PA)": "retraitPA", "(Retrait PM)": "retraitPM", "(Vole PA)": "pa", "(Vole PM)": "pm",
  "Soins": "soin", "(PV rendus)": "soin", "(Repousse de case)": "dmgPoussee", "(Attire de case)": "attirer",
};

/** <img> of one of the game's text icons ("" without key). */
function gameIcon(key) {
  return key ? `<img class="stat-icon-img" src="icons/effets/${key}.png" alt="" width="16" height="16">` : "";
}

function statIcon(label) {
  if (STAT_ICON_KEYS[label]) return gameIcon(STAT_ICON_KEYS[label]);
  // "% Résistance Terre", "Dommages Feu", "(vol Eau)", "(soins Meilleur élément)"...
  const m = /^\(?(% Résistance|Résistance|Dommages|dommages|vol|soins) (Terre|Feu|Eau|Air|Neutre|Meilleur élément)\)?$/.exec(label);
  if (!m) return "";
  if (!m[1].includes("Résistance")) return gameIcon(ELEMENT_ICON_KEYS[m[2]]);
  return m[2] === "Meilleur élément" ? gameIcon("resMultiElement") : gameIcon("res" + m[2]);
}

// Namespaced "wawabuilder-..." on purpose: WawaBuilder, the 2.51 builder and the 2.73 builder
// are all hosted under the same yoyoune.github.io origin (only the path differs), and
// localStorage is scoped per ORIGIN, not per path. Sharing key names would make the sites
// silently share (and overwrite) each other's saved builds/equipment/etc. - and the item ids
// of Jondo are not the 2.73 ones - so these keys must stay unique to WawaBuilder.
const STORAGE_KEY = "wawabuilder-equipped-v1";
const STORAGE_KEY_CUSTOM = "wawabuilder-customization-v1";
const BUILD_CATEGORIES = ["30", "60", "90", "120", "150", "180", "199", "200"];
// Tiers before 2026-12-14 (20, 40, ... 180): a saved build's old tag goes up to the next current tier.
const OLD_BUILD_CATEGORY = { "20": "30", "40": "60", "80": "90", "100": "120", "140": "150", "160": "180" };

const STORAGE_KEY_BUILDS = "wawabuilder-saved-builds-v1";
const STORAGE_KEY_HIDDEN = "wawabuilder-hidden-v1";
const STORAGE_KEY_ATELIER = "wawabuilder-atelier-v1";
const STORAGE_KEY_MOBILE_MODE = "wawabuilder-mobile-mode-v1";

// Applied as soon as the script runs (before main()'s async data fetch resolves) so there's
// no flash of the desktop layout on a phone that already had the mode turned on last visit.
// Falls back to auto-detecting a narrow/touch device the very first time (no stored choice
// yet) - after that the button's explicit on/off always wins, it's never re-guessed.
(function initMobileMode() {
  let stored = null;
  try { stored = localStorage.getItem(STORAGE_KEY_MOBILE_MODE); } catch (e) { /* storage unavailable - ignore */ }
  const enabled = stored !== null
    ? stored === "1"
    : (window.matchMedia && window.matchMedia("(max-width: 820px)").matches);
  document.body.classList.toggle("mobile-mode", enabled);
})();

// "bonus" filters check the set's bonus tiers; "item" filters check whether any
// individual piece in the set grants that stat; "other" catches sets with none of
// the four main stats on any of their items.
const SET_FILTER_DEFS = [
  { key: "pa", label: "Bonus pano PA", kind: "bonus", stat: "PA" },
  { key: "pm", label: "Bonus pano PM", kind: "bonus", stat: "PM" },
  { key: "force", label: "Pano Force", kind: "item", stat: "Force" },
  { key: "intelligence", label: "Pano Intelligence", kind: "item", stat: "Intelligence" },
  { key: "chance", label: "Pano Chance", kind: "item", stat: "Chance" },
  { key: "agilite", label: "Pano Agilité", kind: "item", stat: "Agilité" },
  { key: "dopou", label: "DoPou", kind: "item", stat: "Dommages Poussée" },
  { key: "docri", label: "DoCri", kind: "item", stat: "Dommages Critiques" },
  { key: "multi", label: "Pano Multi", kind: "computed" },
];

// Which equipment slots a panoplie must contain at least one piece of (dofus/familier
// excluded per request - only "real" equipment slots make sense to filter by here).
const SLOT_TYPE_FILTER_DEFS = [
  { key: "coiffe", label: "Coiffe" },
  { key: "cape", label: "Cape" },
  { key: "amulette", label: "Amulette" },
  { key: "arme", label: "Arme" },
  { key: "bouclier", label: "Bouclier" },
  { key: "anneau", label: "Anneau" },
  { key: "ceinture", label: "Ceinture" },
  { key: "bottes", label: "Bottes" },
];
let activeSlotTypeFilters = new Set();
let activeSlotTypeExcludeFilters = new Set();

let ITEMS = [];
let ITEMS_BY_SLOT = new Map();
let ITEMS_BY_ID = new Map();
let SETS_BY_ID = new Map();
let SET_FLAGS = new Map();
/** setId -> highest item level in that set */
let SET_MAX_LEVEL = new Map();
let EFFECT_LABELS = [];
let activeSetFilters = new Set();
/** [{ stat, minValue }] */
let activeStatFilters = [];
let itemNoPanoFilterActive = false;
let itemWithPanoFilterActive = false;
let activeBuildCategoryFilter = null;

/** uiSlotId -> item object (or undefined) */
let equipped = {};
/** uiSlotId -> { effectIndex: chosenValue } */
let rollOverrides = {};
/** uiSlotId -> [{ label, value }] */
let forgemagie = {};
// The "Reliques de boss" (stored as "parchotage") and "Prestige" sections were taken out of the builder on 2026-12-09
// (user: the server has neither): builds and links saved with those fields still load, the fields are ignored.
/** statLabel -> points allocated from the level-based characteristic point budget */
let characteristicPoints = {};
/** Permanent statistics counted in each of the 6 characteristics (PERMANENT_STAT_STEPS) */
let permanentStat = PERMANENT_STAT_DEFAULT;
/** Level (20-100) of the familier, montilier or mount: as in game, one level whatever the pet worn */
let petLevel = PET_LEVEL_DEFAULT;
/** data/familiers.json: { niveaux: [20, 30 ... 100], valeurs: { itemId: { effectId: [value at each level] } } } (Nos ajouts\outils\niveaux-familiers) */
let PET_LEVELS = { niveaux: [], valeurs: {} };
/** [{ name, charLevel, equipped: {uiSlotId:itemId}, rollOverrides, forgemagie, characteristicPoints, permanentStat, petLevel, savedAt }] */
let savedBuilds = [];
/** ordered list of item ids sent to the atelier */
let atelierOrder = [];
/** data/drops.json: where each item is obtained in game (Nos ajouts\outils\Generer-Drops-Builder.ps1) */
let DROPS = { objets: {}, monstres: {}, conditions: [], ressources: {} };
/** itemId -> true once the user has clicked the validate checkmark for it */
let atelierDone = {};
/** name of the build last loaded/saved, so "Enregistrer" updates it without re-prompting */
let activeBuildName = null;
/** itemId set - hidden from the item browser until "Réinitialiser" is pressed */
let hiddenItemIds = new Set();
/** setId set - hidden from the panoplie browser until "Réinitialiser" is pressed */
let hiddenSetIds = new Set();

/** Whether item/panoplie/sort names show their id in parentheses - off by default, toggled
 * by the topbar "ID" button (see idSuffix). Not persisted - resets to off on reload. */
let showIds = false;
/** Tracks which set/breed modal is currently open, so toggling "ID" can re-render it in
 * place instead of leaving stale text behind - null when the corresponding modal is closed. */
let currentSetPreviewId = null;
let currentClassBreedId = null;

let activeUiSlot = null;
/** resolved category key for the open browser: a plain dataSlot, or "dragodinde"/"trophee" */
let activeCategory = null;

let BREEDS = [];

async function main() {
  // items/sets are rewritten by every Jondo sync (Synchroniser-Jondo.cmd): "no-cache" makes the browser
  // revalidate them (cheap 304 when unchanged) instead of showing a stale copy for up to 10 min after a publish.
  const [items, sets, breeds, drops, petLevels, gameIcons] = await Promise.all([
    fetch("data/items.json", { cache: "no-cache" }).then(r => r.json()),
    fetch("data/sets.json", { cache: "no-cache" }).then(r => r.json()),
    fetch("data/spells.json", { cache: "no-cache" }).then(r => r.json()),
    // where each item is obtained (Atelier); the rest of the builder works without it
    fetch("data/drops.json", { cache: "no-cache" }).then(r => r.json()).catch(() => null),
    // bonuses of the familiers, montiliers and mounts at each level; without it they stay at level 100
    fetch("data/familiers.json", { cache: "no-cache" }).then(r => r.json()).catch(() => null),
    // the game's own icon of each effect; without it the lines keep the icon of the statistic they name
    fetch("data/icones.json", { cache: "no-cache" }).then(r => r.json()).catch(() => null),
  ]);
  BREEDS = breeds;
  if (drops) DROPS = drops;
  if (petLevels) PET_LEVELS = petLevels;
  if (gameIcons) GAME_ICONS = gameIcons.effets;

  ITEMS = items;
  const labelSet = new Set();
  for (const item of items) {
    // Every item is in its perfect roll in game (Jondo gives a new item the top of each die, DatabaseManager.FreshEffect;
    // 2026-12-15 user request): a characteristic line shows only that value. A weapon's hit lines ("(dommages Eau)",
    // "(vol Air)"...) keep their range, as in game.
    for (const effect of item.effects || []) {
      if (effect.min !== undefined && effect.max !== undefined && effect.min !== effect.max && !(effect.label || "").trim().startsWith("(")) {
        effect.min = effect.max;
        effect.diceNum = effect.max;
        effect.diceSide = 0;
      }
    }
    ITEMS_BY_ID.set(item.id, item);
    if (!ITEMS_BY_SLOT.has(item.slot)) ITEMS_BY_SLOT.set(item.slot, []);
    ITEMS_BY_SLOT.get(item.slot).push(item);
    for (const effect of item.effects || []) labelSet.add(stripSign(effect.label));
  }
  for (const set of sets) {
    SETS_BY_ID.set(set.id, set);
    for (const tier of set.bonuses || []) for (const effect of tier) labelSet.add(stripSign(effect.label));
  }
  EFFECT_LABELS = [...labelSet].sort((a, b) => a.localeCompare(b));

  for (const set of SETS_BY_ID.values()) {
    SET_FLAGS.set(set.id, computeSetFlags(set));
    SET_MAX_LEVEL.set(set.id, computeSetMaxLevel(set));
  }

  loadCustomization();   // first: the pet's level is applied when it is put on
  loadEquipped();
  loadSavedBuilds();
  loadHidden();
  loadAtelier();
  handleImportFromUrl();
  renderPaperdoll();
  renderCharacteristicPointsGrid();
  renderBaseStats();
  renderStats();
  renderBuildCategoryFilterChips();
  renderSavedBuildsList();
  renderSetsFilterChips();
  renderSetsSlotTypeFilterChips();
  renderSetsSlotTypeExcludeFilterChips();
  renderStatFilterChips();

  const mobileModeBtn = document.getElementById("mobileModeBtn");
  mobileModeBtn.classList.toggle("active", document.body.classList.contains("mobile-mode"));
  mobileModeBtn.addEventListener("click", (ev) => {
    const enabled = document.body.classList.toggle("mobile-mode");
    ev.target.classList.toggle("active", enabled);
    try { localStorage.setItem(STORAGE_KEY_MOBILE_MODE, enabled ? "1" : "0"); } catch (e) { /* storage unavailable - ignore */ }
  });

  document.getElementById("showIdsBtn").addEventListener("click", (ev) => {
    showIds = !showIds;
    ev.target.classList.toggle("active", showIds);
    // Re-render every surface that currently shows a name (item ids, set ids, spell ids) -
    // cheap and idempotent, so just always doing it beats tracking exactly what's visible.
    renderItemList();
    renderSetsList();
    if (currentSetPreviewId !== null) openSetPreview(currentSetPreviewId);
    if (currentClassBreedId !== null) openClassSpells(currentClassBreedId);
  });
  document.getElementById("browserClose").addEventListener("click", closeSidePanel);
  document.getElementById("detailClose").addEventListener("click", closeSidePanel);
  document.getElementById("setsBrowserClose").addEventListener("click", closeSidePanel);
  document.getElementById("setsSearchInput").addEventListener("input", renderSetsList);
  document.getElementById("setsSortSelect").addEventListener("change", renderSetsList);
  document.getElementById("setsLevelMinInput").addEventListener("input", renderSetsList);
  document.getElementById("setsLevelMaxInput").addEventListener("input", renderSetsList);
  document.getElementById("levelMinInput").addEventListener("input", renderItemList);
  document.getElementById("levelMaxInput").addEventListener("input", renderItemList);
  document.getElementById("categoryPickerClose").addEventListener("click", closeCategoryPicker);
  document.getElementById("categoryPickerOverlay").addEventListener("click", (ev) => {
    if (ev.target.id === "categoryPickerOverlay") closeCategoryPicker();
  });
  document.getElementById("itemNoPanoFilterBtn").addEventListener("click", (ev) => {
    itemNoPanoFilterActive = !itemNoPanoFilterActive;
    ev.target.classList.toggle("active", itemNoPanoFilterActive);
    renderItemList();
  });
  document.getElementById("itemWithPanoFilterBtn").addEventListener("click", (ev) => {
    itemWithPanoFilterActive = !itemWithPanoFilterActive;
    ev.target.classList.toggle("active", itemWithPanoFilterActive);
    renderItemList();
  });
  document.querySelectorAll(".collapsible-header").forEach(header => {
    header.addEventListener("click", () => header.closest(".collapsible-section").classList.toggle("collapsed"));
  });
  document.getElementById("setModalClose").addEventListener("click", closeSetPreview);
  document.getElementById("setModalOverlay").addEventListener("click", (ev) => {
    if (ev.target.id === "setModalOverlay") closeSetPreview();
  });
  document.getElementById("compareBuildsBtn").addEventListener("click", openCompareModal);
  document.getElementById("compareModalClose").addEventListener("click", closeCompareModal);
  document.getElementById("compareModalOverlay").addEventListener("click", (ev) => {
    if (ev.target.id === "compareModalOverlay") closeCompareModal();
  });
  document.getElementById("compareSelectA").addEventListener("change", renderComparison);
  document.getElementById("compareSelectB").addEventListener("change", renderComparison);
  document.getElementById("compatibleSetsClose").addEventListener("click", closeCompatibleSetsModal);
  document.getElementById("compatibleSetsModalOverlay").addEventListener("click", (ev) => {
    if (ev.target.id === "compatibleSetsModalOverlay") closeCompatibleSetsModal();
  });
  document.getElementById("buildCategoryModalClose").addEventListener("click", () => {
    document.getElementById("buildCategoryModalOverlay").classList.add("hidden");
  });
  document.getElementById("buildCategoryModalOverlay").addEventListener("click", (ev) => {
    if (ev.target.id === "buildCategoryModalOverlay") document.getElementById("buildCategoryModalOverlay").classList.add("hidden");
  });
  document.getElementById("atelierBtn").addEventListener("click", openAtelierModal);
  document.getElementById("atelierClearBtn").addEventListener("click", clearAtelier);
  document.getElementById("atelierModalClose").addEventListener("click", closeAtelierModal);
  document.getElementById("atelierModalOverlay").addEventListener("click", (ev) => {
    if (ev.target.id === "atelierModalOverlay") closeAtelierModal();
  });
  document.getElementById("hiddenItemsBtn").addEventListener("click", openHiddenItemsModal);
  document.getElementById("hiddenSetsBtn").addEventListener("click", openHiddenSetsModal);
  document.getElementById("hiddenModalClose").addEventListener("click", closeHiddenModal);
  document.getElementById("hiddenModalOverlay").addEventListener("click", (ev) => {
    if (ev.target.id === "hiddenModalOverlay") closeHiddenModal();
  });
  document.getElementById("unhideAllBtn").addEventListener("click", unhideAllInCurrentModal);
  document.getElementById("weaponDamageBtn").addEventListener("click", openWeaponDamageModal);
  document.getElementById("weaponDamageModalClose").addEventListener("click", closeWeaponDamageModal);
  document.getElementById("weaponDamageModalOverlay").addEventListener("click", (ev) => {
    if (ev.target.id === "weaponDamageModalOverlay") closeWeaponDamageModal();
  });
  document.getElementById("classSpellsBtn").addEventListener("click", openClassPicker);
  document.getElementById("classPickerModalClose").addEventListener("click", closeClassPicker);
  document.getElementById("classPickerModalOverlay").addEventListener("click", (ev) => {
    if (ev.target.id === "classPickerModalOverlay") closeClassPicker();
  });
  document.getElementById("classSpellsModalClose").addEventListener("click", closeClassSpells);
  document.getElementById("classSpellsModalOverlay").addEventListener("click", (ev) => {
    if (ev.target.id === "classSpellsModalOverlay") closeClassSpells();
  });
  initWikiMenu();
  document.getElementById("paPmPickerModalClose").addEventListener("click", closePaPmPicker);
  document.getElementById("paPmPickerModalOverlay").addEventListener("click", (ev) => {
    if (ev.target.id === "paPmPickerModalOverlay") closePaPmPicker();
  });
  document.getElementById("paPmPaBtn").addEventListener("click", () => openPaPmList("pa"));
  document.getElementById("paPmPmBtn").addEventListener("click", () => openPaPmList("pm"));
  document.getElementById("paPmListModalClose").addEventListener("click", closePaPmList);
  document.getElementById("paPmListModalOverlay").addEventListener("click", (ev) => {
    if (ev.target.id === "paPmListModalOverlay") closePaPmList();
  });
  document.getElementById("paPmSearchInput").addEventListener("input", renderPaPmList);
  document.getElementById("paPmSortSelect").addEventListener("change", renderPaPmList);
  document.getElementById("paPmLevelMinInput").addEventListener("input", renderPaPmList);
  document.getElementById("paPmLevelMaxInput").addEventListener("input", renderPaPmList);
  document.getElementById("paPmAddStatFilterBtn").addEventListener("click", addPaPmStatFilter);
  document.getElementById("paPmNoPanoFilterBtn").addEventListener("click", (ev) => {
    paPmNoPanoFilterActive = !paPmNoPanoFilterActive;
    ev.target.classList.toggle("active", paPmNoPanoFilterActive);
    renderPaPmList();
  });
  document.getElementById("paPmWithPanoFilterBtn").addEventListener("click", (ev) => {
    paPmWithPanoFilterActive = !paPmWithPanoFilterActive;
    ev.target.classList.toggle("active", paPmWithPanoFilterActive);
    renderPaPmList();
  });
  document.getElementById("allEquipModalClose").addEventListener("click", closeAllEquipList);
  document.getElementById("allEquipModalOverlay").addEventListener("click", (ev) => {
    if (ev.target.id === "allEquipModalOverlay") closeAllEquipList();
  });
  document.getElementById("allEquipSearchInput").addEventListener("input", renderAllEquipList);
  document.getElementById("allEquipSortSelect").addEventListener("change", renderAllEquipList);
  document.getElementById("allEquipLevelMinInput").addEventListener("input", renderAllEquipList);
  document.getElementById("allEquipLevelMaxInput").addEventListener("input", renderAllEquipList);
  document.getElementById("allEquipAddStatFilterBtn").addEventListener("click", addAllEquipStatFilter);
  document.getElementById("allEquipNoPanoFilterBtn").addEventListener("click", (ev) => {
    allEquipNoPanoFilterActive = !allEquipNoPanoFilterActive;
    ev.target.classList.toggle("active", allEquipNoPanoFilterActive);
    renderAllEquipList();
  });
  document.getElementById("allEquipWithPanoFilterBtn").addEventListener("click", (ev) => {
    allEquipWithPanoFilterActive = !allEquipWithPanoFilterActive;
    ev.target.classList.toggle("active", allEquipWithPanoFilterActive);
    renderAllEquipList();
  });
  document.addEventListener("keydown", (ev) => {
    if (ev.key === "Escape") { closeSetPreview(); closeCompareModal(); closeCategoryPicker(); closeCompatibleSetsModal(); closeAtelierModal(); closeHiddenModal(); closeWeaponDamageModal(); closeClassPicker(); closeClassSpells(); closePaPmPicker(); closePaPmList(); closeAllEquipList(); }
  });
  const doSaveBuild = () => {
    const input = document.getElementById("buildNameInput");
    const name = input.value.trim();
    if (!name) return;
    const exists = savedBuilds.some(b => b.name === name);
    if (exists && name !== activeBuildName && !confirm(`Un build nommé "${name}" existe déjà. L'écraser ?`)) return;
    saveCurrentAsBuild(name);
    activeBuildName = name;
  };
  document.getElementById("saveBuildBtn").addEventListener("click", doSaveBuild);
  initBuildClassSelect();
  document.getElementById("buildNameInput").addEventListener("keydown", (ev) => {
    if (ev.key === "Enter") doSaveBuild();
  });

  document.getElementById("searchInput").addEventListener("input", renderItemList);
  document.getElementById("sortSelect").addEventListener("change", renderItemList);
  document.getElementById("charLevel").addEventListener("input", () => {
    renderItemList();
    renderBaseStats();
    updateCharacteristicPointsBudget();
    renderStats();
    renderPaperdoll();
    renderCurrentlyEquipped();
  });
  document.getElementById("resetBtn").addEventListener("click", () => {
    if (!confirm("Retirer tout l'équipement (et les réglages de jet/forgemagie) ?")) return;
    equipped = {};
    rollOverrides = {};
    forgemagie = {};
    characteristicPoints = {};
    permanentStat = PERMANENT_STAT_DEFAULT;
    petLevel = PET_LEVEL_DEFAULT;
    hiddenItemIds = new Set();
    hiddenSetIds = new Set();
    activeBuildName = null;
    document.getElementById("buildNameInput").value = "";
    setSelectedBuildBreed(0);
    saveEquipped();
    saveCustomization();
    saveHidden();
    renderPaperdoll();
    renderCharacteristicPointsGrid();
    renderStats();
    renderItemList();
    renderSetsList();
    closeSidePanel();
  });
}

function getCharLevel() {
  const v = parseInt(document.getElementById("charLevel").value, 10);
  if (isNaN(v)) return 200;
  return Math.min(200, Math.max(1, v));
}

// ---------- Persistence ----------

function loadEquipped() {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    if (!raw) return;
    const ids = JSON.parse(raw);
    for (const [uiSlotId, itemId] of Object.entries(ids)) {
      const item = ITEMS_BY_ID.get(itemId);
      if (item) equipped[uiSlotId] = petAtLevel(item, petLevel);
    }
  } catch (e) {
    console.warn("Could not restore saved build", e);
  }
}

function equippedToIds() {
  const ids = {};
  for (const [uiSlotId, item] of Object.entries(equipped)) ids[uiSlotId] = item.id;
  return ids;
}

function equippedFromIds(ids, level) {
  const map = {};
  for (const [uiSlotId, itemId] of Object.entries(ids || {})) {
    const item = ITEMS_BY_ID.get(itemId);
    if (item) map[uiSlotId] = petAtLevel(item, level);
  }
  return map;
}

function saveEquipped() {
  localStorage.setItem(STORAGE_KEY, JSON.stringify(equippedToIds()));
}

function loadCustomization() {
  try {
    const raw = localStorage.getItem(STORAGE_KEY_CUSTOM);
    if (!raw) return;
    const data = JSON.parse(raw);
    rollOverrides = data.rollOverrides || {};
    forgemagie = data.forgemagie || {};
    characteristicPoints = data.characteristicPoints || {};
    permanentStat = validPermanentStat(data.permanentStat);
    petLevel = validPetLevel(data.petLevel);
  } catch (e) {
    console.warn("Could not restore saved customization", e);
  }
}

function saveCustomization() {
  localStorage.setItem(STORAGE_KEY_CUSTOM, JSON.stringify({ rollOverrides, forgemagie, characteristicPoints, permanentStat, petLevel }));
}

// A build, a link or a browser that has none of these two choices (saved before 2026-12-31) counts the maximum.
function validPermanentStat(value) {
  return PERMANENT_STAT_STEPS.includes(value) ? value : PERMANENT_STAT_DEFAULT;
}

function validPetLevel(value) {
  return PET_LEVELS.niveaux.includes(value) ? value : PET_LEVEL_DEFAULT;
}

/** A familier, montilier or mount with its bonuses at the given level (a bonus still at 0 is left out, as in game); any other item as is. */
function petAtLevel(item, level) {
  const values = item && PET_LEVELS.valeurs[item.id];
  if (!values) return item;
  const base = ITEMS_BY_ID.get(item.id);
  const chosen = validPetLevel(level);
  const rank = PET_LEVELS.niveaux.indexOf(chosen);
  const effects = [];
  for (const effect of base.effects || []) {
    const v = values[effect.effectId] ? values[effect.effectId][rank] : effect.max;
    if (v) effects.push({ ...effect, min: v, max: v, diceNum: v, diceSide: 0 });
  }
  return { ...base, effects, petLevel: chosen };
}

/** "Nv. 60", and the chosen level after it for a familier, montilier or mount. */
function itemLevelText(item) {
  return "Nv. " + item.level + (item.petLevel ? ` · ★ ${item.petLevel}` : "");
}

function setPetLevel(level) {
  petLevel = validPetLevel(level);
  if (equipped["familier"]) equipped["familier"] = petAtLevel(equipped["familier"], petLevel);
  hideEquippedTooltip();   // the tile is drawn again: the bubble of the former one would stay
  saveCustomization();
  renderPaperdoll();
  renderCurrentlyEquipped();
  renderItemList();
  renderStats();
}

function setPermanentStat(value) {
  permanentStat = validPermanentStat(value);
  saveCustomization();
  renderCharacteristicPointsGrid();
  renderStats();
  renderPaperdoll();
}

let closeValueMenu = () => {};

/** Small drop-down menu of values under a button: options = [{ value, title }]; closed by a choice, a click elsewhere, Escape or a scroll. */
function openValueMenu(anchor, title, options, current, onPick) {
  const wasOpenHere = anchor.getAttribute("aria-expanded") === "true";
  closeValueMenu();
  if (wasOpenHere) return;

  const menu = document.createElement("div");
  menu.className = "value-menu";
  menu.setAttribute("role", "menu");
  const head = document.createElement("div");
  head.className = "value-menu-title";
  head.textContent = title;
  menu.appendChild(head);
  for (const { value, title: hint } of options) {
    const opt = document.createElement("button");
    opt.type = "button";
    opt.className = "value-menu-option" + (value === current ? " active" : "");
    opt.setAttribute("role", "menuitemradio");
    opt.setAttribute("aria-checked", String(value === current));
    opt.textContent = value;
    if (hint) opt.title = hint;
    opt.addEventListener("click", () => { closeValueMenu(); onPick(value); });
    menu.appendChild(opt);
  }
  document.body.appendChild(menu);
  anchor.setAttribute("aria-expanded", "true");

  // under the button, or above it when there is no room left below; always inside the window
  const a = anchor.getBoundingClientRect(), m = menu.getBoundingClientRect();
  const top = a.bottom + 4 + m.height > window.innerHeight ? Math.max(4, a.top - 4 - m.height) : a.bottom + 4;
  menu.style.top = `${top}px`;
  menu.style.left = `${Math.max(4, Math.min(a.left, window.innerWidth - m.width - 4))}px`;

  const onDown = (ev) => { if (!menu.contains(ev.target) && !anchor.contains(ev.target)) closeValueMenu(); };
  const onKey = (ev) => { if (ev.key === "Escape") closeValueMenu(); };
  const onScroll = (ev) => { if (!menu.contains(ev.target)) closeValueMenu(); };
  document.addEventListener("pointerdown", onDown, true);
  document.addEventListener("keydown", onKey);
  document.addEventListener("scroll", onScroll, true);
  window.addEventListener("resize", onScroll);
  closeValueMenu = () => {
    closeValueMenu = () => {};
    menu.remove();
    anchor.setAttribute("aria-expanded", "false");
    document.removeEventListener("pointerdown", onDown, true);
    document.removeEventListener("keydown", onKey);
    document.removeEventListener("scroll", onScroll, true);
    window.removeEventListener("resize", onScroll);
  };
}

function loadHidden() {
  try {
    const raw = localStorage.getItem(STORAGE_KEY_HIDDEN);
    if (!raw) return;
    const data = JSON.parse(raw);
    hiddenItemIds = new Set(data.items || []);
    hiddenSetIds = new Set(data.sets || []);
  } catch (e) {
    console.warn("Could not restore hidden items/panoplies", e);
  }
}

function saveHidden() {
  localStorage.setItem(STORAGE_KEY_HIDDEN, JSON.stringify({ items: [...hiddenItemIds], sets: [...hiddenSetIds] }));
}

function loadAtelier() {
  try {
    const raw = localStorage.getItem(STORAGE_KEY_ATELIER);
    if (!raw) return;
    const data = JSON.parse(raw);
    atelierOrder = (data.order || []).filter(id => ITEMS_BY_ID.has(id));
    atelierDone = data.done || {};
  } catch (e) {
    console.warn("Could not restore atelier", e);
  }
}

function saveAtelier() {
  localStorage.setItem(STORAGE_KEY_ATELIER, JSON.stringify({ order: atelierOrder, done: atelierDone }));
}

function addItemToAtelier(itemId) {
  if (!atelierOrder.includes(itemId)) atelierOrder.push(itemId);
  saveAtelier();
}

function removeItemFromAtelier(itemId) {
  atelierOrder = atelierOrder.filter(id => id !== itemId);
  delete atelierDone[itemId];
  saveAtelier();
  renderAtelierModal();
}

function clearAtelier() {
  if (atelierOrder.length === 0) return;
  if (!confirm("Vider l'atelier (retirer tous les objets) ?")) return;
  atelierOrder = [];
  atelierDone = {};
  saveAtelier();
  renderAtelierModal();
}

function sendAllEquippedToAtelier() {
  const ids = new Set(Object.values(equipped).map(it => it.id));
  if (ids.size === 0) return;
  for (const id of ids) addItemToAtelier(id);
  renderAtelierModal();
}

function sendSetToAtelier(set) {
  for (const itemId of set.itemIds) addItemToAtelier(itemId);
  renderAtelierModal();
}

function loadSavedBuilds() {
  try {
    const raw = localStorage.getItem(STORAGE_KEY_BUILDS);
    if (!raw) return;
    savedBuilds = JSON.parse(raw) || [];
    // migrate the old single "category" field to the new multi-select "categories" array
    for (const b of savedBuilds) {
      if (!b.categories) b.categories = b.category ? [b.category] : [];
      delete b.category;
      b.categories = [...new Set(b.categories.map(c => OLD_BUILD_CATEGORY[c] || c))];
    }
  } catch (e) {
    console.warn("Could not restore saved builds list", e);
    savedBuilds = [];
  }
}

function persistSavedBuilds() {
  localStorage.setItem(STORAGE_KEY_BUILDS, JSON.stringify(savedBuilds));
}

// ---------- Mes builds ----------

// Class a build is attributed to (breed id, 0 = "None", the default). Picked in the dropdown next to the build name,
// stored with the build on "Enregistrer".
let selectedBuildBreed = 0;

/** Male head 1 of a class: SmallHead_<breed*10 + sex>, sex 0 = male. */
function buildBreedHead(breedId) {
  return `icons/heads/SmallHead_${breedId * 10}.png`;
}

function buildBreedName(breedId) {
  const breed = BREEDS.find(b => b.id === breedId);
  return breed ? breed.name : "";
}

function setSelectedBuildBreed(breedId) {
  selectedBuildBreed = breedId || 0;
  renderBuildClassSelect();
}

function closeBuildClassMenu() {
  const menu = document.getElementById("buildClassMenu");
  if (!menu) return;
  menu.classList.add("hidden");
  document.getElementById("buildClassBtn").setAttribute("aria-expanded", "false");
}

/** Button = current class (head icon, or "Classe" when None); menu = "None" + the classes in breed order, icons only. */
function renderBuildClassSelect() {
  const btn = document.getElementById("buildClassBtn");
  const menu = document.getElementById("buildClassMenu");
  if (!btn || !menu) return;

  btn.innerHTML = selectedBuildBreed
    ? `<img src="${buildBreedHead(selectedBuildBreed)}" alt=""><span class="chevron">▾</span>`
    : `<span>Classe</span><span class="chevron">▾</span>`;
  btn.title = selectedBuildBreed ? `Classe : ${buildBreedName(selectedBuildBreed)}` : "Classe du build (None)";

  menu.innerHTML = "";
  const addOption = (breedId, label, content) => {
    const opt = document.createElement("button");
    opt.type = "button";
    opt.className = "build-class-option" + (selectedBuildBreed === breedId ? " active" : "");
    opt.title = label;
    opt.setAttribute("role", "menuitem");
    opt.innerHTML = content;
    opt.addEventListener("click", () => {
      setSelectedBuildBreed(breedId);
      closeBuildClassMenu();
    });
    menu.appendChild(opt);
  };
  addOption(0, "None", "None");
  // BREEDS also holds the "Sorts communs" pseudo-class (id 0) - not a playable class.
  for (const breed of BREEDS.filter(b => b.id >= 1).sort((a, b) => a.id - b.id)) {
    addOption(breed.id, breed.name, `<img src="${buildBreedHead(breed.id)}" alt="">`);
  }
}

function initBuildClassSelect() {
  renderBuildClassSelect();
  document.getElementById("buildClassBtn").addEventListener("click", (ev) => {
    ev.stopPropagation();
    const menu = document.getElementById("buildClassMenu");
    const willOpen = menu.classList.contains("hidden");
    menu.classList.toggle("hidden", !willOpen);
    document.getElementById("buildClassBtn").setAttribute("aria-expanded", String(willOpen));
  });
  document.addEventListener("click", (ev) => {
    if (!ev.target.closest("#buildClassSelect")) closeBuildClassMenu();
  });
  document.addEventListener("keydown", (ev) => { if (ev.key === "Escape") closeBuildClassMenu(); });
}

function saveCurrentAsBuild(name) {
  const existingIdx = savedBuilds.findIndex(b => b.name === name);
  const snapshot = {
    name,
    charLevel: getCharLevel(),
    equipped: equippedToIds(),
    rollOverrides: JSON.parse(JSON.stringify(rollOverrides)),
    forgemagie: JSON.parse(JSON.stringify(forgemagie)),
    characteristicPoints: JSON.parse(JSON.stringify(characteristicPoints)),
    permanentStat,
    petLevel,
    breedId: selectedBuildBreed,
    categories: existingIdx >= 0 ? savedBuilds[existingIdx].categories : [],
    savedAt: new Date().toISOString(),
  };
  if (existingIdx >= 0) savedBuilds[existingIdx] = snapshot;
  else savedBuilds.push(snapshot);

  persistSavedBuilds();
  renderSavedBuildsList();
}

/** activeBuildCategoryFilter === null means "None" - builds with zero categories assigned
    (the implicit default, not an actual tag). Any other value filters to builds whose
    categories array includes that tag. */
function renderBuildCategoryFilterChips() {
  const row = document.getElementById("buildCategoryFilterRow");
  if (!row) return;
  row.innerHTML = "";

  const noneChip = document.createElement("button");
  noneChip.type = "button";
  noneChip.className = "filter-chip" + (activeBuildCategoryFilter === null ? " active" : "");
  noneChip.textContent = "None";
  noneChip.addEventListener("click", () => {
    activeBuildCategoryFilter = null;
    renderBuildCategoryFilterChips();
    renderSavedBuildsList();
  });
  row.appendChild(noneChip);

  for (const cat of BUILD_CATEGORIES) {
    const chip = document.createElement("button");
    chip.type = "button";
    chip.className = "filter-chip" + (activeBuildCategoryFilter === cat ? " active" : "");
    chip.textContent = cat;
    chip.addEventListener("click", () => {
      activeBuildCategoryFilter = cat;
      renderBuildCategoryFilterChips();
      renderSavedBuildsList();
    });
    row.appendChild(chip);
  }
}

/** A build can belong to several categories at once (multi-toggle, modal stays open),
    "None" isn't a real tag - it's just what a build with an empty categories array shows as. */
function openBuildCategoryPicker(build) {
  if (!build.categories) build.categories = [];
  const body = document.getElementById("buildCategoryModalBody");
  body.innerHTML = "";
  for (const cat of BUILD_CATEGORIES) {
    const btn = document.createElement("button");
    btn.type = "button";
    btn.className = "category-choice-btn" + (build.categories.includes(cat) ? " active" : "");
    btn.innerHTML = `<span>${escapeHtml(cat)}</span>`;
    btn.addEventListener("click", () => {
      const idx = build.categories.indexOf(cat);
      if (idx >= 0) build.categories.splice(idx, 1);
      else build.categories.push(cat);
      persistSavedBuilds();
      renderSavedBuildsList();
      openBuildCategoryPicker(build);
    });
    body.appendChild(btn);
  }
  if (build.categories.length > 0) {
    const clearBtn = document.createElement("button");
    clearBtn.type = "button";
    clearBtn.className = "category-choice-btn";
    clearBtn.innerHTML = `<span>Aucune catégorie (None)</span>`;
    clearBtn.addEventListener("click", () => {
      build.categories = [];
      persistSavedBuilds();
      renderSavedBuildsList();
      document.getElementById("buildCategoryModalOverlay").classList.add("hidden");
    });
    body.appendChild(clearBtn);
  }
  document.getElementById("buildCategoryModalOverlay").classList.remove("hidden");
}

// ---------- Export / import a build via shareable link ----------

function encodeBuildForUrl(snapshot) {
  const json = JSON.stringify(snapshot);
  const bytes = new TextEncoder().encode(json);
  let binary = "";
  bytes.forEach(b => { binary += String.fromCharCode(b); });
  return btoa(binary).replace(/\+/g, "-").replace(/\//g, "_").replace(/=+$/, "");
}

function decodeBuildFromUrl(encoded) {
  const b64 = encoded.replace(/-/g, "+").replace(/_/g, "/");
  const binary = atob(b64);
  const bytes = Uint8Array.from(binary, c => c.charCodeAt(0));
  const json = new TextDecoder().decode(bytes);
  return JSON.parse(json);
}

function exportBuild(build) {
  const snapshot = {
    name: build.name,
    charLevel: build.charLevel,
    equipped: build.equipped,
    rollOverrides: build.rollOverrides,
    forgemagie: build.forgemagie,
    characteristicPoints: build.characteristicPoints,
    permanentStat: build.permanentStat,
    petLevel: build.petLevel,
    breedId: build.breedId || 0,
  };
  const url =`${location.origin}${location.pathname}?import=${encodeBuildForUrl(snapshot)}`;
  if (navigator.clipboard) navigator.clipboard.writeText(url).catch(() => {});
  prompt('Lien du build (déjà copié dans le presse-papier) - à partager :', url);
}

/** On load, ?import=<encoded build> lets anyone who opens the link pull that build
    straight into their own saved builds - no server/account involved, it's all in the URL. */
function handleImportFromUrl() {
  const params = new URLSearchParams(location.search);
  const encoded = params.get("import");
  if (!encoded) return;
  history.replaceState(null, "", location.pathname);

  let snapshot;
  try {
    snapshot = decodeBuildFromUrl(encoded);
  } catch (e) {
    snapshot = null;
  }
  if (!snapshot || typeof snapshot !== "object" || !snapshot.equipped) {
    alert("Lien de build invalide ou corrompu.");
    return;
  }

  const name = snapshot.name || "Build importé";
  const overwrite = savedBuilds.some(b => b.name === name);
  const msg = overwrite
    ? `Importer le build "${name}" ? Un build du même nom existe déjà et sera écrasé.`
    : `Importer le build "${name}" dans vos builds enregistrés ?`;
  if (!confirm(msg)) return;

  const finalSnapshot = { ...snapshot, name, savedAt: new Date().toISOString() };
  const existingIdx = savedBuilds.findIndex(b => b.name === name);
  if (existingIdx >= 0) savedBuilds[existingIdx] = finalSnapshot;
  else savedBuilds.push(finalSnapshot);
  persistSavedBuilds();
}

function loadBuildByName(name) {
  const build = savedBuilds.find(b => b.name === name);
  if (!build) return;

  permanentStat = validPermanentStat(build.permanentStat);
  petLevel = validPetLevel(build.petLevel);
  equipped = equippedFromIds(build.equipped, petLevel);
  rollOverrides = JSON.parse(JSON.stringify(build.rollOverrides || {}));
  forgemagie = JSON.parse(JSON.stringify(build.forgemagie || {}));
  characteristicPoints = JSON.parse(JSON.stringify(build.characteristicPoints || {}));
  if (build.charLevel) document.getElementById("charLevel").value = build.charLevel;

  activeBuildName = name;
  document.getElementById("buildNameInput").value = name;
  setSelectedBuildBreed(build.breedId || 0);

  saveEquipped();
  saveCustomization();
  closeSidePanel();
  renderPaperdoll();
  renderCharacteristicPointsGrid();
  renderBaseStats();
  renderStats();
}

function renameBuildByName(oldName) {
  const newName = prompt("Nouveau nom du build :", oldName);
  if (newName === null) return;
  const trimmed = newName.trim();
  if (!trimmed || trimmed === oldName) return;
  if (savedBuilds.some(b => b.name === trimmed) && !confirm(`Un build nommé "${trimmed}" existe déjà. L'écraser ?`)) return;

  savedBuilds = savedBuilds.filter(b => b.name !== trimmed);
  const build = savedBuilds.find(b => b.name === oldName);
  if (build) build.name = trimmed;

  if (activeBuildName === oldName) {
    activeBuildName = trimmed;
    document.getElementById("buildNameInput").value = trimmed;
  }
  persistSavedBuilds();
  renderSavedBuildsList();
}

function deleteBuildByName(name) {
  if (!confirm(`Supprimer le build "${name}" ?`)) return;
  savedBuilds = savedBuilds.filter(b => b.name !== name);
  if (activeBuildName === name) {
    activeBuildName = null;
    document.getElementById("buildNameInput").value = "";
    setSelectedBuildBreed(0);
  }
  persistSavedBuilds();
  renderSavedBuildsList();
}

function renderSavedBuildsList() {
  const listEl = document.getElementById("savedBuildsList");
  listEl.innerHTML = "";
  if (savedBuilds.length === 0) {
    listEl.innerHTML = '<div class="stat-empty">Aucun build enregistré.</div>';
    return;
  }

  const visibleBuilds = activeBuildCategoryFilter === null
    ? savedBuilds.filter(b => !b.categories || b.categories.length === 0)
    : savedBuilds.filter(b => b.categories && b.categories.includes(activeBuildCategoryFilter));

  if (visibleBuilds.length === 0) {
    listEl.innerHTML = '<div class="stat-empty">Aucun build dans cette catégorie.</div>';
    return;
  }

  visibleBuilds.forEach((build, visIdx) => {
    const row = document.createElement("div");
    row.className = "build-row";

    const nameCell = document.createElement("div");
    nameCell.className = "build-name-cell";

    const renameBtn = document.createElement("button");
    renameBtn.className = "rename-btn";
    renameBtn.textContent = "✎";
    renameBtn.title = "Renommer";
    renameBtn.addEventListener("click", () => renameBuildByName(build.name));
    nameCell.appendChild(renameBtn);

    if (build.breedId) {
      const classIcon = document.createElement("img");
      classIcon.className = "build-class-icon";
      classIcon.src = buildBreedHead(build.breedId);
      classIcon.alt = "";
      classIcon.title = buildBreedName(build.breedId);
      nameCell.appendChild(classIcon);
    }

    const name = document.createElement("span");
    name.className = "build-name";
    name.title = build.name + (build.categories && build.categories.length ? ` [${build.categories.join(", ")}]` : "");
    name.textContent = build.name;
    nameCell.appendChild(name);

    row.appendChild(nameCell);

    const actionsTop = document.createElement("div");
    actionsTop.className = "build-actions-top";

    const categoryBtn = document.createElement("button");
    categoryBtn.className = "category-btn";
    categoryBtn.innerHTML = '<img class="build-row-icon" src="icons/ui/categories.png" alt="">';
    categoryBtn.title = build.categories && build.categories.length ? `Catégories : ${build.categories.join(", ")}` : "Choisir une/des catégorie(s)";
    categoryBtn.addEventListener("click", () => openBuildCategoryPicker(build));
    actionsTop.appendChild(categoryBtn);

    const loadBtn = document.createElement("button");
    loadBtn.className = "load-btn";
    loadBtn.textContent = "📂";
    loadBtn.title = "Charger";
    loadBtn.addEventListener("click", () => loadBuildByName(build.name));
    actionsTop.appendChild(loadBtn);

    const exportBtn = document.createElement("button");
    exportBtn.className = "share-btn";
    exportBtn.innerHTML = '<img class="build-row-icon" src="icons/ui/export.png" alt="">';
    exportBtn.title = "Exporter (lien à partager)";
    exportBtn.addEventListener("click", () => exportBuild(build));
    actionsTop.appendChild(exportBtn);

    row.appendChild(actionsTop);

    const actionsBottom = document.createElement("div");
    actionsBottom.className = "build-actions-bottom";

    const upBtn = document.createElement("button");
    upBtn.className = "move-btn";
    upBtn.textContent = "▲";
    upBtn.title = "Monter";
    upBtn.disabled = visIdx === 0;
    upBtn.addEventListener("click", () => moveBuildInView(build, -1, visibleBuilds));
    actionsBottom.appendChild(upBtn);

    const downBtn = document.createElement("button");
    downBtn.className = "move-btn";
    downBtn.textContent = "▼";
    downBtn.title = "Descendre";
    downBtn.disabled = visIdx === visibleBuilds.length - 1;
    downBtn.addEventListener("click", () => moveBuildInView(build, 1, visibleBuilds));
    actionsBottom.appendChild(downBtn);

    const delBtn = document.createElement("button");
    delBtn.className = "delete-btn";
    delBtn.textContent = "×";
    delBtn.title = "Supprimer";
    delBtn.addEventListener("click", () => deleteBuildByName(build.name));
    actionsBottom.appendChild(delBtn);

    row.appendChild(actionsBottom);
    listEl.appendChild(row);
  });
}

/** Moves a build by one step within the currently visible (filtered) list, so a single
    press always produces a single visible move - swaps its position with whichever
    build is its neighbor in that view, wherever the two of them sit in the real array. */
function moveBuildInView(build, direction, visibleBuilds) {
  const visIdx = visibleBuilds.indexOf(build);
  const targetVisIdx = visIdx + direction;
  if (targetVisIdx < 0 || targetVisIdx >= visibleBuilds.length) return;
  const otherBuild = visibleBuilds[targetVisIdx];

  const absIdxA = savedBuilds.indexOf(build);
  const absIdxB = savedBuilds.indexOf(otherBuild);
  [savedBuilds[absIdxA], savedBuilds[absIdxB]] = [savedBuilds[absIdxB], savedBuilds[absIdxA]];
  persistSavedBuilds();
  renderSavedBuildsList();
}

// ---------- Compare builds ----------

function populateCompareSelects() {
  const sorted = [...savedBuilds].sort((a, b) => a.name.localeCompare(b.name));
  const options = sorted.map(b => `<option value="${escapeHtml(b.name)}">${escapeHtml(b.name)}</option>`).join("");
  const selA = document.getElementById("compareSelectA");
  const selB = document.getElementById("compareSelectB");
  const prevA = selA.value, prevB = selB.value;
  selA.innerHTML = options;
  selB.innerHTML = options;
  if (sorted.some(b => b.name === prevA)) selA.value = prevA;
  if (sorted.some(b => b.name === prevB)) selB.value = prevB;
  else if (sorted.length > 1) selB.value = sorted[1].name;
}

function openCompareModal() {
  if (savedBuilds.length < 2) {
    alert("Il faut au moins 2 builds enregistrés pour pouvoir les comparer.");
    return;
  }
  populateCompareSelects();
  renderComparison();
  document.getElementById("compareModalOverlay").classList.remove("hidden");
}

function closeCompareModal() {
  document.getElementById("compareModalOverlay").classList.add("hidden");
}

function statsForBuild(build) {
  return computeCombinedStats(
    equippedFromIds(build.equipped, build.petLevel),
    build.rollOverrides || {},
    build.forgemagie || {},
    build.charLevel || 200,
    build.characteristicPoints || {},
    validPermanentStat(build.permanentStat)
  );
}

function renderComparison() {
  const resultEl = document.getElementById("compareResult");
  const nameA = document.getElementById("compareSelectA").value;
  const nameB = document.getElementById("compareSelectB").value;
  const buildA = savedBuilds.find(b => b.name === nameA);
  const buildB = savedBuilds.find(b => b.name === nameB);
  resultEl.innerHTML = "";
  if (!buildA || !buildB) return;

  const statsA = statsForBuild(buildA);
  const statsB = statsForBuild(buildB);

  const labels = new Set([...statsA.keys(), ...statsB.keys()]);
  const entries = [...labels].filter(l => !isWeaponEffect(l)).map(label => [label, statsA.get(label) || 0, statsB.get(label) || 0]);
  const filtered = entries.filter(([, a, b]) => a !== 0 || b !== 0);
  const sorted = sortStatEntries(filtered);

  const header = document.createElement("div");
  header.className = "compare-header-row";
  header.innerHTML = `<span>Statistique</span><span>${escapeHtml(buildA.name)}</span><span>${escapeHtml(buildB.name)}</span>`;
  resultEl.appendChild(header);

  if (sorted.length === 0) {
    resultEl.innerHTML += '<div class="stat-empty">Aucune statistique à comparer.</div>';
    return;
  }

  const cellClass = (v, other) => v > other ? "compare-pos" : v < other ? "compare-neg" : "compare-eq";
  const fmt = (v) => (v >= 0 ? "+" : "") + v;
  for (const [label, valueA, valueB] of sorted) {
    const row = document.createElement("div");
    row.className = "compare-row";
    row.innerHTML = `<span>${statIcon(label)} ${escapeHtml(label)}</span><span class="${cellClass(valueA, valueB)}">${fmt(valueA)}</span><span class="${cellClass(valueB, valueA)}">${fmt(valueB)}</span>`;
    resultEl.appendChild(row);
  }
}

// ---------- Wiki menu (topbar dropdown) ----------

// Entries of the Wiki dropdown. Each one opens its own wiki page, routed as `#wiki/<key>` on the
// same page: the topbar/background stay, the builder columns are hidden and #wikiPage (empty for
// now - the text of each section will go there) is shown instead.
const WIKI_PAGES = [
  { key: "presentation", label: "Présentation du serveur" },
  { key: "aide-aux-classes", label: "Aide aux classes" },
  { key: "donjon", label: "Donjon" },
  { key: "avis-de-recherche", label: "Avis de recherche" },
  { key: "anomalie-temporelle", label: "Anomalie Temporelle" },
  { key: "stasis", label: "Stasis" },
  { key: "songe", label: "Songe" },
  { key: "sorts-communs", label: "Sorts communs" },
  { key: "forgemagie", label: "Forgemagie" },
  { key: "drop", label: "Drop" },
  { key: "familiers", label: "Familiers / Montiliers" },
  { key: "montures", label: "Montures" },
];

// Data of the icon-button pages (data/wiki.json): dungeons (teleporter order, with level + boss monster id),
// anomaly guardians and wanted notices. Icons are the monster portraits in icons/monsters/<monsterId>.png.
let wikiData = null;
async function loadWikiData() {
  if (!wikiData) wikiData = await fetch("data/wiki.json", { cache: "no-cache" }).then(r => r.json());
  return wikiData;
}

/** URL-safe slug of an entry name ("Culbutœuf" -> "culbutoeuf", "Château Ensablé" -> "chateau-ensable"). */
function wikiSlug(name) {
  return name.normalize("NFD").replace(/[̀-ͯ]/g, "").toLowerCase()
    .replace(/œ/g, "oe").replace(/æ/g, "ae").replace(/[^a-z0-9]+/g, "-").replace(/^-+|-+$/g, "");
}

/** Route slug of an entry: its own `slug` field when set (two entries can share a display name), else the name's slug. */
function wikiEntrySlug(entry) {
  return entry.slug || wikiSlug(entry.name);
}

// Which list of data/wiki.json each icon category reads.
const WIKI_ENTRY_LISTS = {
  "donjon": d => d.dungeons,
  "anomalie-temporelle": d => d.anomalies,
  "avis-de-recherche": d => d.avis,
};

/** Icon button (a link): opens the entry's own wiki page, #wiki/<category>/<slug>. */
function wikiIconButton(entry, catKey) {
  const btn = document.createElement("a");
  btn.className = "wiki-icon-btn";
  btn.href = `#wiki/${catKey}/${wikiEntrySlug(entry)}`;
  btn.title = entry.name;
  const img = document.createElement("img");
  img.src = entry.icon || `icons/monsters/${entry.monsterId}.png`;
  img.alt = "";
  img.addEventListener("error", () => { img.style.visibility = "hidden"; });
  btn.appendChild(img);
  const label = document.createElement("span");
  label.textContent = entry.name;
  btn.appendChild(label);
  return btn;
}

/** Fills `el` with one paragraph per line of `text` (text is optional: empty until the content is written).
 *  Consecutive lines starting with "- " become a bullet list. */
function wikiFillText(el, text) {
  el.innerHTML = "";
  if (!text) return;
  let list = null;
  let table = null;
  let tableClass = "";
  for (const raw of String(text).split(/\n+/)) {
    const line = raw.trim();
    if (!line) continue;
    // "{echanges:familier}" / "{echanges:montilier}" = table of the pets of data/drops.json with their exchange NPC.
    const ech = /^\{echanges:(familier|montilier)\}$/.exec(line);
    if (ech) { list = null; table = null; el.appendChild(wikiExchangeTable(ech[1])); continue; }
    // "{table:left}" right before a table = left-aligned, wrapping cells (long multi-line texts).
    if (line === "{table:left}") { tableClass = " wiki-table-left"; continue; }
    // "{table:roles}" = strengths of the classes: cells are "★★", "★", "(★★)", "★(★)", "E", "D", "E / D" or "-" (empty).
    if (line === "{table:roles}") { tableClass = " wiki-table-roles"; continue; }
    if (line === "{legende:roles}") { list = null; table = null; el.appendChild(wikiRolesLegend()); continue; }
    // "| a | b" lines form a table (first row = header, bold blue).
    if (line.startsWith("|")) {
      list = null;
      if (!table) {
        const wrap = document.createElement("div");
        wrap.className = "wiki-table-wrap";
        table = document.createElement("table");
        table.className = "wiki-table" + tableClass;
        wrap.appendChild(table);
        el.appendChild(wrap);
        table.header = true;
      }
      // A line starting with "| |" has an EMPTY first cell (e.g. the top-left corner of a double-entry table).
      let rowText = line.replace(/^\|\s*/, "");
      const emptyFirst = rowText.startsWith("|");
      if (emptyFirst) rowText = rowText.replace(/^\|\s*/, "");
      const cells = rowText.split(/\s+\|\s+|\s+\|$/).map(c => c.trim());
      if (emptyFirst) cells.unshift("");
      const tr = document.createElement("tr");
      for (const c of cells) {
        const cell = document.createElement(table.header ? "th" : "td");
        // "<br>" inside a cell = new line ; {c:colour|text} inline markup is allowed in cells.
        for (const part of c.split(/\s*<br>\s*/)) {
          const ln = document.createElement("div");
          ln.className = "wiki-cell-line";
          if (!tableClass.includes("roles") || !wikiAppendRole(ln, part)) wikiAppendInline(ln, part);
          cell.appendChild(ln);
        }
        tr.appendChild(cell);
      }
      if (table.header) { const thead = document.createElement("thead"); thead.appendChild(tr); table.appendChild(thead); table.header = false; table.tbody = document.createElement("tbody"); table.appendChild(table.tbody); }
      else table.tbody.appendChild(tr);
      continue;
    }
    table = null;
    tableClass = "";
    // "### Title" = big bold sub-heading under a section (colour given by {c:...|} inside), e.g. the subarea name of a wanted notice.
    const sub3 = /^###\s+(.*)$/.exec(line);
    if (sub3) {
      list = null;
      const h = document.createElement("h5");
      h.className = "wiki-subheading";
      wikiAppendInline(h, sub3[1]);
      el.appendChild(h);
      continue;
    }
    // "## Title" = section heading (bold, red, larger).
    const head = /^##\s+(.*)$/.exec(line);
    if (head) {
      list = null;
      const h = document.createElement("h4");
      h.className = "wiki-heading";
      wikiAppendInline(h, head[1]);
      el.appendChild(h);
      continue;
    }
    // A line made only of {figure:path|alt} is a centered illustration.
    // Optional third part = display width in px ({figure:path|alt|520}).
    const fig = /^\{figure:([^}|]+)(?:\|([^}|]*))?(?:\|(\d+))?\}$/.exec(line);
    if (fig) {
      list = null;
      const f = document.createElement("figure");
      f.className = "wiki-figure";
      const img = document.createElement("img");
      img.src = fig[1];
      img.alt = fig[2] || "";
      if (fig[3]) img.style.width = fig[3] + "px";
      f.appendChild(img);
      el.appendChild(f);
      continue;
    }
    let target;
    let content = line;
    if (/^-\s+/.test(line)) {
      if (!list) { list = document.createElement("ul"); el.appendChild(list); }
      target = document.createElement("li");
      list.appendChild(target);
      content = line.replace(/^-\s+/, "");
    } else {
      list = null;
      target = document.createElement("p");
      if (line.startsWith("=>")) target.className = "wiki-arrow";
      // ">> text" = indented sub-line (e.g. a monster's own mechanic under its icon line).
      if (/^>>\s+/.test(line)) {
        target.className = "wiki-sub"; content = line.replace(/^>>\s+/, "");
        // ">> - text" = bullet under a sub-line (further indented, smaller text).
        if (/^-\s+/.test(content)) { target.className = "wiki-sub wiki-sub-bullet"; content = content.replace(/^-\s+/, ""); }
      }
      el.appendChild(target);
    }
    // (a ">> {icon:...}Name" sub-line keeps its indent and also gets the miniature layout)
    if (target.tagName === "P" && /^\{icon:/.test(content)) target.classList.add("wiki-icon-line");
    // Labels "Mécanique ... :", "Présentation :", "Objectif :" and "Invocation Ashi-Magari :" (up to the colon) are bold + underlined.
    const lab = /^((?:(?:\d+\S*\s+)?[Mm][ée]canique[^:]*|Pr[ée]sentation[^:]*|Objectif|G[ée]n[ée]ralit[ée]s|Donjon à vagues|Particularité[^:]*|Auroraire Xelorium|Invocation Ashi-Magari)\s*:)/.exec(content);
    if (lab) {
      const s = document.createElement("span");
      s.className = "wiki-label";
      s.textContent = lab[1];
      target.appendChild(s);
      content = content.slice(lab[1].length);
    }
    wikiAppendInline(target, content);
  }
}

/** One mark of the "{table:roles}" table: gold stars (major role), silver star (decent role), E / D badges, "-" = nothing.
 *  Parentheses (depends on the lineage) keep the colour of the text. False when `mark` is ordinary text. */
function wikiAppendRole(target, mark) {
  if (mark === "-") return true;
  // "★(★)" = decent role, major one with one of the lineages: a silver star, then a gold star in parentheses.
  if (mark === "★(★)") {
    const box = document.createElement("span");
    box.className = "role-stars";
    box.setAttribute("role", "img");
    box.title = "Rôle correct, majeur selon la lignée";
    box.setAttribute("aria-label", box.title);
    const star = (kind) => {
      const el = document.createElement("span");
      el.className = kind;
      el.appendChild(document.createElement("i")).className = "role-star";
      return el;
    };
    box.append(star("role-minor"), "(", star("role-major"), ")");
    target.appendChild(box);
    return true;
  }
  const stars = /^(\()?(★{1,2})\)?$/.exec(mark);
  if (stars) {
    const major = stars[2].length === 2;
    const box = document.createElement("span");
    box.className = `role-stars ${major ? "role-major" : "role-minor"}`;
    box.setAttribute("role", "img");
    const label = (major ? "Rôle majeur" : "Rôle correct") + (stars[1] ? ", selon la lignée" : "");
    box.setAttribute("aria-label", label);
    box.title = label;
    if (stars[1]) box.append("(");
    for (let i = 0; i < stars[2].length; i++) {
      const star = document.createElement("i");
      star.className = "role-star";
      box.appendChild(star);
    }
    if (stars[1]) box.append(")");
    target.appendChild(box);
    return true;
  }
  if (!/^[ED]( \/ [ED])?$/.test(mark)) return false;
  for (const letter of mark.split(" / ")) {
    const badge = document.createElement("span");
    badge.className = `role-badge role-badge-${letter.toLowerCase()}`;
    badge.textContent = letter;
    badge.title = letter === "E" ? "Érosion" : "Debuff";
    target.appendChild(badge);
  }
  return true;
}

/** Legend of the "{table:roles}" table ("{legende:roles}"). */
function wikiRolesLegend() {
  const box = document.createElement("div");
  box.className = "roles-legend";
  for (const [mark, text] of [["★★", "Rôle majeur"], ["★", "Rôle correct"], ["( )", "Selon la lignée choisie"], ["E", "Érosion"], ["D", "Debuff"]]) {
    const item = document.createElement("span");
    item.className = "roles-legend-item";
    if (!wikiAppendRole(item, mark)) item.append(Object.assign(document.createElement("span"), { textContent: mark }));
    item.append(Object.assign(document.createElement("span"), { textContent: text }));
    box.appendChild(item);
  }
  return box;
}

/** Table of every familier (or montilier): its cost, the monsters that drop the resource, where its exchange NPC stands.
 *  Read from data/drops.json, so it follows the game without rewriting the page. */
function wikiExchangeTable(kind) {
  const wrap = document.createElement("div");
  wrap.className = "wiki-table-wrap";
  const table = document.createElement("table");
  table.className = "wiki-table wiki-exchange-table";
  const addRow = (parent, tag, cells) => {
    const tr = document.createElement("tr");
    for (const content of cells) {
      const cell = document.createElement(tag);
      cell.append(content);
      tr.appendChild(cell);
    }
    parent.appendChild(tr);
  };
  const thead = document.createElement("thead");
  addRow(thead, "th", [kind === "montilier" ? "Montilier" : "Familier", "Coût", "PNJ d'échange", "Ressource obtenue sur (100 %)"]);
  const tbody = document.createElement("tbody");
  const items = (ITEMS_BY_SLOT.get("familier") || [])
    .filter(i => !isMonture(i) && isMontilier(i) === (kind === "montilier"))
    .sort((a, b) => a.name.localeCompare(b.name, "fr"));
  for (const item of items) {
    const src = (DROPS.objets[item.id] || []).find(s => s.s === "echange");
    if (!src) continue;
    const name = document.createElement("div");
    name.className = "wiki-exchange-name";
    const label = document.createElement("span");
    label.textContent = item.name;
    name.append(itemIconEl(item, "🐾", "item-icon"), label);
    const monsters = src.x.map(([id]) => dropMonsterNames(DROPS.ressources[id] || []).join(", ")).filter(Boolean).join(" ; ");
    addRow(tbody, "td", [name, src.x.map(([, res, n]) => `${n} × ${res}`).join(" + "), src.l, monsters]);
  }
  table.append(thead, tbody);
  wrap.appendChild(table);
  return wrap;
}

/** Appends `content` to `target`, turning inline markers into elements:
 *  {icon:path|alt|height} = small picture (alt and height optional),
 *  {c:white|blue|green|violet|gold|text} = coloured text. */
function wikiAppendInline(target, content) {
  const re = /\{icon:([^}|]+)(?:\|([^}|]*))?(?:\|(\d+))?\}|\{c:(white|blue|green|violet|gold)\|([^}]*)\}/g;
  let last = 0, m;
  while ((m = re.exec(content))) {
    if (m.index > last) target.appendChild(document.createTextNode(content.slice(last, m.index)));
    if (m[1]) {
      const ic = document.createElement("img");
      ic.className = "wiki-inline-icon";
      ic.src = m[1];
      ic.alt = m[2] || "";
      if (m[3]) ic.style.height = m[3] + "px";
      target.appendChild(ic);
    } else {
      const s = document.createElement("span");
      s.className = "wiki-c-" + m[4];
      s.textContent = m[5];
      target.appendChild(s);
    }
    last = m.index + m[0].length;
  }
  if (last < content.length) target.appendChild(document.createTextNode(content.slice(last)));
}

/** One entry's page: dungeons get two titled columns (the dungeon / Succès), other entries a single column. */
function renderWikiEntry(root, catKey, entry) {
  document.title = `${entry.name} — Wiki WawaBuilder`;
  // Dungeon pages have no separate header: the left column's title is the dungeon name.
  if (catKey !== "donjon") {
    const head = document.createElement("div");
    head.className = "wiki-entry-head";
    const img = document.createElement("img");
    img.src = `icons/monsters/${entry.monsterId}.png`;
    img.alt = "";
    img.addEventListener("error", () => { img.style.display = "none"; });
    head.appendChild(img);
    const title = document.createElement("h2");
    title.textContent = entry.name;
    head.appendChild(title);
    root.appendChild(head);
  }

  if (catKey === "donjon") {
    root.appendChild(wikiDungeonColumns(entry));
  } else {
    const one = document.createElement("div");
    one.className = "wiki-single-col";
    one.appendChild(wikiMakeCol("", entry.text));
    root.appendChild(one);
  }
}

/** One titled text column (grey panel). */
function wikiMakeCol(heading, text, titleClass) {
  const col = document.createElement("section");
  col.className = "wiki-text-col";
  if (heading) {
    const h3 = document.createElement("h3");
    if (titleClass) h3.className = titleClass;
    h3.textContent = heading;
    col.appendChild(h3);
  }
  const body = document.createElement("div");
  body.className = "wiki-text-body";
  wikiFillText(body, text);
  col.appendChild(body);
  return col;
}

// Boss of the event dungeons: their achievements keep the game's own conditions, without the Stasis 2 rule.
const WIKI_EVENT_BOSSES = new Set([1179, 872, 1194, 3306, 5653, 5664, 5666, 3142, 3293, 3294, 3295]);

/** Text of the Succès column (2026-12-31): the challenge achievements need Stasis 2 at least, and every dungeon has one
 *  achievement for its boss beaten in Stasis 4 at the modulated level. The titans have no Stasis: text unchanged. */
function wikiSuccessText(entry) {
  const text = entry.succes || "";
  const boss = /\{c:gold\|(.+?) \([^()|]+\)\}/.exec(text);
  if (entry.special === "titan" || !boss) return text;
  const rule = WIKI_EVENT_BOSSES.has(entry.monsterId) ? "" : "Tous ces succès demandent la Stasis 2 au minimum.\n";
  return `${rule}${text}\n{c:gold|${boss[1]} (Stasis 4)} : Vaincre le boss dans son donjon, en Stasis 4 et en niveau modulé (aucun challenge à réussir).`;
}

/** The 2 columns of a dungeon: dungeon (white title) | Succès (gold). */
function wikiDungeonColumns(entry) {
  const cols = document.createElement("div");
  cols.className = "wiki-two-col wiki-dungeon-cols";
  cols.appendChild(wikiMakeCol(entry.name, entry.normal, "wiki-title-white"));
  cols.appendChild(wikiMakeCol("Succès", wikiSuccessText(entry), "wiki-title-gold"));
  return cols;
}

// Dungeon columns: one per Stasis bracket of the game (2026-12-30). `tranche` is written by WawaSync --wiki with the
// server's own rule; an entry without it takes the bracket just above its level, like the server does.
const WIKI_DUNGEON_TRANCHES = [30, 60, 90, 120, 150, 180, 199, 200];
function wikiDungeonTranche(entry) {
  if (WIKI_DUNGEON_TRANCHES.includes(entry.tranche)) return entry.tranche;
  return WIKI_DUNGEON_TRANCHES.find(t => entry.level <= t) || 200;
}

// Dungeons that are one big boss alone, not classic dungeons: `special` is written by WawaSync --wiki (official family
// « Gardiens solitaires » or the wiki's Titan pages).
const WIKI_DUNGEON_SPECIALS = { "super-boss": "Super boss", "titan": "Titan" };

/** Large framed card of a super boss or a titan (big portrait, its kind, its dungeon's name). */
function wikiBossCard(entry, catKey) {
  const card = document.createElement("a");
  card.className = `wiki-boss-card wiki-boss-${entry.special}`;
  card.href = `#wiki/${catKey}/${wikiEntrySlug(entry)}`;
  card.title = entry.name;
  const img = document.createElement("img");
  img.src = `icons/monsters/grand/${entry.monsterId}.png`;
  img.alt = "";
  img.addEventListener("error", () => { img.src = `icons/monsters/${entry.monsterId}.png`; }, { once: true });
  const kind = document.createElement("span");
  kind.className = "wiki-boss-kind";
  kind.textContent = WIKI_DUNGEON_SPECIALS[entry.special];
  const name = document.createElement("span");
  name.className = "wiki-boss-name";
  name.textContent = entry.name;
  card.append(img, kind, name);
  return card;
}

/** The dungeons of one bracket: [classic ones, super bosses then titans]. */
function wikiTrancheDungeons(data, tranche) {
  const all = data.dungeons.filter(d => wikiDungeonTranche(d) === tranche);
  const kinds = Object.keys(WIKI_DUNGEON_SPECIALS);
  return [all.filter(d => !kinds.includes(d.special)), kinds.flatMap(k => all.filter(d => d.special === k))];
}

/** Bracket asked by the route #wiki/donjon/<30|60|...>; 0 for the page of all brackets or a dungeon's own slug. */
function wikiRouteTranche(key, slug) {
  return key === "donjon" && WIKI_DUNGEON_TRANCHES.includes(Number(slug)) ? Number(slug) : 0;
}

/** Row of links above a bracket's dungeons: every bracket (the current one highlighted), then all the dungeons. */
function wikiTrancheNav(current) {
  const nav = document.createElement("nav");
  nav.className = "wiki-tranche-nav";
  for (const t of [...WIKI_DUNGEON_TRANCHES, 0]) {
    const a = document.createElement("a");
    a.href = t ? `#wiki/donjon/${t}` : "#wiki/donjon";
    a.textContent = t ? `Donjon ${t}` : "Tous";
    if (t === current) { a.className = "active"; a.setAttribute("aria-current", "page"); }
    nav.appendChild(a);
  }
  return nav;
}

// Categories whose icons open the entry in a window over the icon page (like the item/set browsers)
// instead of replacing the page. Route stays #wiki/<category>/<slug>, so the link is shareable and
// closing the window goes back to #wiki/<category>.
const WIKI_MODAL_CATEGORIES = new Set(["anomalie-temporelle", "donjon", "avis-de-recherche"]);

function closeWikiEntryModal() {
  const ov = document.getElementById("wikiEntryOverlay");
  if (ov) ov.classList.add("hidden");
}

/** Closes the entry window by going back to the category's icon page. */
function dismissWikiEntryModal() {
  const m = /^#wiki\/([a-z0-9-]+)\/[a-z0-9-]+$/.exec(location.hash);
  const root = document.getElementById("wikiPage");
  const tranche = (root && root.dataset.tranche) || ""; // dungeon opened from a bracket's page: back to that page
  if (m) location.hash = `#wiki/${m[1]}${tranche ? `/${tranche}` : ""}`;
  else closeWikiEntryModal();
}

function openWikiEntryModal(entry, catKey) {
  const modal = document.getElementById("wikiEntryModal");
  const title = document.getElementById("wikiEntryTitle");
  const body = document.getElementById("wikiEntryBody");
  if (!modal || !title || !body) return;
  title.innerHTML = "";
  body.innerHTML = "";
  // Dungeons: big transparent window holding the 2 columns (the columns carry the titles).
  const dj = catKey === "donjon";
  modal.classList.toggle("wiki-entry-modal-dj", dj);
  modal.classList.toggle("modal-xwide", dj);
  modal.classList.toggle("modal-medium", !dj);
  if (dj) {
    body.appendChild(wikiDungeonColumns(entry));
  } else {
    const img = document.createElement("img");
    img.className = "wiki-modal-icon";
    img.src = `icons/monsters/${entry.monsterId}.png`;
    img.alt = "";
    img.addEventListener("error", () => { img.style.display = "none"; });
    title.appendChild(img);
    title.appendChild(document.createTextNode(entry.name));
    const col = document.createElement("div");
    col.className = "wiki-text-body wiki-modal-text";
    wikiFillText(col, entry.text);
    body.appendChild(col);
  }
  body.scrollTop = 0;
  document.title = `${entry.name} — Wiki WawaBuilder`;
  document.getElementById("wikiEntryOverlay").classList.remove("hidden");
}

async function renderWikiPage(key, slug) {
  const root = document.getElementById("wikiPage");
  if (!root) return;
  // Opening/closing an entry window keeps the icon page underneath as it is (same scroll position).
  const tranche = wikiRouteTranche(key, slug);
  const entrySlug = tranche ? "" : slug;
  const keepList = !!key && WIKI_MODAL_CATEGORIES.has(key) && root.dataset.listKey === key && root.childElementCount > 0
    && (!!entrySlug || (root.dataset.tranche || "") === (tranche ? String(tranche) : ""));
  closeWikiEntryModal();
  if (!keepList) { root.innerHTML = ""; delete root.dataset.listKey; delete root.dataset.tranche; }
  if (!key) return;
  let data;
  try { data = await loadWikiData(); } catch (e) { console.error("wiki.json", e); return; }
  if (root.dataset.page !== (slug ? `${key}/${slug}` : key)) return; // route changed while loading

  if (!WIKI_ENTRY_LISTS[key]) {
    // Page without icons: one single text page (data.pages[<category>].text), empty until written.
    const page = data.pages && data.pages[key];
    if (page && page.text) {
      const one = document.createElement("div");
      one.className = "wiki-single-col" + (page.large ? " wiki-single-wide" : "");
      const col = document.createElement("section");
      col.className = "wiki-text-col";
      const body = document.createElement("div");
      body.className = "wiki-text-body";
      wikiFillText(body, page.text);
      col.appendChild(body);
      one.appendChild(col);
      root.appendChild(one);
    }
    return;
  }

  let modalEntry = null;
  if (entrySlug) {
    const entry = WIKI_ENTRY_LISTS[key](data).find(e => wikiEntrySlug(e) === entrySlug);
    if (entry && !WIKI_MODAL_CATEGORIES.has(key)) { renderWikiEntry(root, key, entry); return; }
    if (!entry) return;
    modalEntry = entry; // window over the category's icon page, rendered below
  }
  if (keepList) { if (modalEntry) openWikiEntryModal(modalEntry, key); return; }

  if (tranche) {
    root.dataset.tranche = String(tranche);
    root.appendChild(wikiTrancheNav(tranche));
    const grid = document.createElement("div");
    grid.className = "wiki-icon-grid";
    const [classic, bosses] = wikiTrancheDungeons(data, tranche);
    for (const d of classic) grid.appendChild(wikiIconButton(d, key));
    root.appendChild(grid);
    // super bosses and titans: centred under all the classic dungeons, never in the middle of the list
    if (bosses.length) {
      const row = document.createElement("div");
      row.className = "wiki-boss-row";
      for (const d of bosses) row.appendChild(wikiBossCard(d, key));
      grid.appendChild(row);
    }
  } else if (key === "donjon") {
    const grid = document.createElement("div");
    grid.className = "wiki-dungeon-grid";
    for (const tranche of WIKI_DUNGEON_TRANCHES) {
      const col = document.createElement("section");
      col.className = "wiki-dungeon-col";
      const titre = document.createElement("h3");
      titre.className = "wiki-dungeon-tranche";
      const lien = document.createElement("a"); // the title opens the page of its bracket alone
      lien.href = `#wiki/${key}/${tranche}`;
      lien.textContent = `Tranche ${tranche}`;
      lien.title = `Voir seulement les donjons de la tranche ${tranche}`;
      titre.appendChild(lien);
      col.appendChild(titre);
      const [classic, bosses] = wikiTrancheDungeons(data, tranche);
      for (const d of classic) col.appendChild(wikiIconButton(d, key));
      for (const d of bosses) col.appendChild(wikiBossCard(d, key)); // always at the end of their column
      grid.appendChild(col);
    }
    root.appendChild(grid);
  } else {
    const grid = document.createElement("div");
    grid.className = "wiki-icon-grid";
    for (const e of WIKI_ENTRY_LISTS[key](data)) grid.appendChild(wikiIconButton(e, key));
    root.appendChild(grid);
  }

  // Optional text (+ illustration beside it) shown under the icons of a category (data.intros[<category>]).
  const intro = data.intros && data.intros[key];
  if (intro) {
    const block = document.createElement("div");
    block.className = "wiki-intro";
    const text = document.createElement("div");
    text.className = "wiki-intro-text wiki-text-body";
    wikiFillText(text, intro.text);
    block.appendChild(text);
    if (intro.image) {
      const fig = document.createElement("img");
      fig.className = "wiki-intro-image";
      fig.src = intro.image;
      fig.alt = intro.alt || "";
      block.appendChild(fig);
    }
    root.appendChild(block);
  }

  if (WIKI_MODAL_CATEGORIES.has(key)) root.dataset.listKey = key;
  if (modalEntry) openWikiEntryModal(modalEntry, key);
}

/** Shows the wiki page matching location.hash (#wiki/<key> or #wiki/<key>/<entry>), or the normal builder otherwise. */
function applyWikiRoute() {
  const m = /^#wiki\/([a-z0-9-]+)(?:\/([a-z0-9-]+))?$/.exec(location.hash);
  const page = m ? WIKI_PAGES.find(p => p.key === m[1]) : null;
  const slug = page && m[2] ? m[2] : "";
  const wikiPage = document.getElementById("wikiPage");
  document.body.classList.toggle("wiki-mode", !!page);
  if (wikiPage) {
    wikiPage.classList.toggle("hidden", !page);
    wikiPage.dataset.page = page ? (slug ? `${page.key}/${slug}` : page.key) : "";
    renderWikiPage(page ? page.key : "", slug);
  }
  // An entry page sets its own title once its data is loaded (renderWikiEntry).
  const tranche = page ? wikiRouteTranche(page.key, slug) : 0;
  document.title = page ? `${page.label}${tranche ? ` ${tranche}` : ""} — Wiki WawaBuilder` : "WawaBuilder";
}

function initWikiMenu() {
  const dropdown = document.getElementById("wikiDropdown");
  const btn = document.getElementById("wikiBtn");
  const menu = document.getElementById("wikiMenu");
  if (!dropdown || !btn || !menu) return;

  const entryClose = document.getElementById("wikiEntryClose");
  const entryOverlay = document.getElementById("wikiEntryOverlay");
  if (entryClose) entryClose.addEventListener("click", dismissWikiEntryModal);
  // Clicking the gaps around/between the dungeon columns closes the window too.
  const entryBody = document.getElementById("wikiEntryBody");
  if (entryBody) entryBody.addEventListener("click", (ev) => {
    if (ev.target === entryBody || ev.target.classList.contains("wiki-dungeon-cols")) dismissWikiEntryModal();
  });
  if (entryOverlay) entryOverlay.addEventListener("click", (ev) => {
    if (ev.target === entryOverlay) dismissWikiEntryModal();
  });
  document.addEventListener("keydown", (ev) => {
    if (ev.key === "Escape" && entryOverlay && !entryOverlay.classList.contains("hidden")) dismissWikiEntryModal();
  });

  // Opens on hover (CSS) and on click/tap (touch devices have no hover).
  const setOpen = (open) => {
    dropdown.classList.toggle("open", open);
    btn.setAttribute("aria-expanded", open ? "true" : "false");
    if (!open) menu.querySelectorAll(".topbar-submenu-wrap.open").forEach(w => w.classList.remove("open"));
  };

  menu.innerHTML = "";
  const menuLink = (href, label) => {
    const entry = document.createElement("a");
    entry.className = "topbar-menu-item";
    entry.setAttribute("role", "menuitem");
    entry.href = href;
    entry.textContent = label;
    entry.addEventListener("click", (ev) => {
      if (ev.defaultPrevented) return;
      setOpen(false);
      // The cursor is still over the menu: drop focus so :focus-within doesn't keep it open.
      if (document.activeElement && document.activeElement.blur) document.activeElement.blur();
    });
    return entry;
  };
  for (const page of WIKI_PAGES) {
    if (page.key !== "donjon") { menu.appendChild(menuLink(`#wiki/${page.key}`, page.label)); continue; }
    // Donjon: hovering it unfolds a second menu, one line per Stasis bracket (Donjon 30, Donjon 60...).
    const wrap = document.createElement("div");
    wrap.className = "topbar-submenu-wrap";
    const parent = document.createElement("a");
    parent.className = "topbar-menu-item topbar-submenu-parent";
    parent.setAttribute("role", "menuitem");
    parent.setAttribute("aria-haspopup", "true");
    parent.href = "#wiki/donjon";
    parent.textContent = page.label;
    parent.addEventListener("click", (ev) => {
      // No hover (phone, tablet): the first tap unfolds the brackets, the second one opens the page of all the dungeons.
      if (window.matchMedia("(hover: none)").matches && !wrap.classList.contains("open")) {
        ev.preventDefault();
        wrap.classList.add("open");
        return;
      }
      setOpen(false);
      parent.blur();
    });
    const sub = document.createElement("div");
    sub.className = "topbar-submenu";
    sub.setAttribute("role", "menu");
    for (const t of WIKI_DUNGEON_TRANCHES) sub.appendChild(menuLink(`#wiki/donjon/${t}`, `Donjon ${t}`));
    sub.appendChild(menuLink("#wiki/donjon", "Tous les donjons"));
    wrap.append(parent, sub);
    menu.appendChild(wrap);
  }

  btn.addEventListener("click", (ev) => { ev.stopPropagation(); setOpen(!dropdown.classList.contains("open")); });
  document.addEventListener("click", (ev) => { if (!dropdown.contains(ev.target)) setOpen(false); });
  document.addEventListener("keydown", (ev) => { if (ev.key === "Escape") setOpen(false); });

  window.addEventListener("hashchange", applyWikiRoute);
  applyWikiRoute();
}

// ---------- Paperdoll ----------

// Visual position of the 3x4 paperdoll grid (in-game equipment doll layout), independent
// of UI_SLOTS's own order (which still drives equip-target resolution elsewhere). null = blank cell.
const PAPERDOLL_LAYOUT = [
  null, "coiffe", "cape",
  "anneau1", "amulette", "anneau2",
  "arme", "ceinture", "bouclier",
  ["artefactLeg1", "artefactLeg2"], "bottes", "familier",
];

function renderPaperdoll() {
  const root = document.getElementById("paperdoll");
  root.innerHTML = "";

  const dofusSlots = UI_SLOTS.filter(s => s.group === "dofus");

  let emptySlotIndex = 0;
  for (const slotId of PAPERDOLL_LAYOUT) {
    if (slotId === null) {
      root.appendChild(renderEmptySlotEl(emptySlotIndex));
      emptySlotIndex++;
      continue;
    }
    if (Array.isArray(slotId)) {
      // Several half-size slots stacked in one grid cell (legendary rune + artifact).
      const pair = document.createElement("div");
      pair.className = "slot-pair";
      for (const id of slotId) pair.appendChild(renderSlotEl(UI_SLOTS.find(s => s.id === id)));
      root.appendChild(pair);
      continue;
    }
    root.appendChild(renderSlotEl(UI_SLOTS.find(s => s.id === slotId)));
  }

  // Row between the grid (Familier, last cell) and the Dofus slots: section label on the left,
  // the "Item PA-PM" shortcut as an icon button on the right (under the Familier slot).
  const labelRow = document.createElement("div");
  labelRow.className = "paperdoll-section-label paperdoll-section-row";
  const label = document.createElement("span");
  label.textContent = "Dofus";
  labelRow.appendChild(label);
  // "Panoplies" and "Item PA-PM" shortcuts side by side (icon buttons, right-aligned under the Familier slot).
  const iconBtns = document.createElement("div");
  iconBtns.className = "paperdoll-icon-btns";
  const makeIconBtn = (id, title, iconSrc, onClick) => {
    const b = document.createElement("button");
    b.type = "button";
    b.id = id;
    b.className = "paperdoll-papm-btn";
    b.title = title;
    b.setAttribute("aria-label", title);
    const img = document.createElement("img");
    img.src = iconSrc;
    img.alt = "";
    b.appendChild(img);
    b.addEventListener("click", onClick);
    return b;
  };
  iconBtns.appendChild(makeIconBtn("setsSearchBtn", "Panoplies", "icons/ui/panoplies.png", openSetsBrowser));
  iconBtns.appendChild(makeIconBtn("paPmBtn", "Item PA-PM", "icons/ui/papm.png", openPaPmPicker));
  labelRow.appendChild(iconBtns);
  root.appendChild(labelRow);

  const dofusWrap = document.createElement("div");
  dofusWrap.className = "paperdoll-dofus";
  for (const uiSlot of dofusSlots) dofusWrap.appendChild(renderSlotEl(uiSlot));
  root.appendChild(dofusWrap);
}

function renderEmptySlotEl(emptySlotIndex) {
  const el = document.createElement("div");
  // The one blank cell of the grid (top-left) holds both "all equipment" actions as two small stacked buttons.
  el.className = "slot slot-empty all-actions-slot";

  const atelierBtn = document.createElement("button");
  atelierBtn.type = "button";
  atelierBtn.className = "atelier-send-all-btn";
  atelierBtn.title = "Envoyer tout l'équipement en atelier";
  const atelierImg = document.createElement("img");
  atelierImg.src = "icons/ui/atelier.png";
  atelierImg.alt = "";
  atelierBtn.appendChild(atelierImg);
  atelierBtn.addEventListener("click", () => sendAllEquippedToAtelier());
  el.appendChild(atelierBtn);

  const browseBtn = document.createElement("button");
  browseBtn.type = "button";
  browseBtn.className = "all-equip-btn";
  browseBtn.title = "Parcourir tout l'équipement";
  const browseImg = document.createElement("img");
  browseImg.src = "icons/ui/tout-equipement.png";
  browseImg.alt = "";
  browseBtn.appendChild(browseImg);
  browseBtn.addEventListener("click", () => openAllEquipList());
  el.appendChild(browseBtn);
  return el;
}

function unequipSlot(uiSlotId) {
  delete equipped[uiSlotId];
  delete rollOverrides[uiSlotId];
  delete forgemagie[uiSlotId];
  saveEquipped();
  saveCustomization();
}

function renderSlotEl(uiSlot) {
  const item = equipped[uiSlot.id];
  const el = document.createElement("div");
  el.className = "slot" + (uiSlot.small ? " slot-small" : "") + (item ? " filled" : "") + (activeUiSlot === uiSlot.id ? " selected" : "") +
    (itemHasUnmetConditions(item) ? " unmet-conditions" : "");
  el.title = item ? item.name : uiSlot.label;

  el.appendChild(itemIconEl(item, uiSlot.icon, "icon"));

  if (item) {
    el.addEventListener("mouseenter", () => showEquippedTooltip(el, fmItemForDisplay(uiSlot.id, item)));
    el.addEventListener("mouseleave", hideEquippedTooltip);
  }

  if (item && forgemagie[uiSlot.id] && forgemagie[uiSlot.id].length > 0) {
    const fmBadge = document.createElement("span");
    fmBadge.className = "fm-badge";
    fmBadge.textContent = "🔥";
    fmBadge.title = "Forgemagie appliquée";
    el.appendChild(fmBadge);
  }

  if (item) {
    const name = document.createElement("div");
    name.className = "item-name";
    name.textContent = item.name;
    el.appendChild(name);

    const level = document.createElement("div");
    level.className = "item-level";
    level.textContent = itemLevelText(item);
    el.appendChild(level);

    const actionRow = document.createElement("div");
    actionRow.className = "slot-action-row";

    if (item.itemSetId && item.itemSetId > 0 && SETS_BY_ID.has(item.itemSetId)) {
      const setBtn = document.createElement("button");
      setBtn.className = "slot-set-btn";
      setBtn.type = "button";
      setBtn.textContent = "Panoplie";
      setBtn.title = "Voir la panoplie";
      setBtn.addEventListener("click", (ev) => {
        ev.stopPropagation();
        openSetPreview(item.itemSetId);
      });
      actionRow.appendChild(setBtn);
    }

    const atelierBtn = document.createElement("button");
    atelierBtn.type = "button";
    atelierBtn.className = "atelier-send-btn";
    atelierBtn.title = "Envoyer en atelier";
    const atelierImg = document.createElement("img");
    atelierImg.src = "icons/ui/atelier.png";
    atelierImg.alt = "";
    atelierBtn.appendChild(atelierImg);
    atelierBtn.addEventListener("click", (ev) => {
      ev.stopPropagation();
      addItemToAtelier(item.id);
    });
    actionRow.appendChild(atelierBtn);
    const cost = exchangeCostEl(item);
    if (cost) actionRow.appendChild(cost);

    el.appendChild(actionRow);

    const editBtn = document.createElement("button");
    editBtn.className = "edit-btn";
    if (item.petLevel) {
      // a familier, montilier or mount has no forgemagie: a star picks its level instead
      editBtn.textContent = "★";
      editBtn.title = `Choisir le niveau (actuel : ${item.petLevel})`;
      editBtn.setAttribute("aria-haspopup", "menu");
      editBtn.addEventListener("click", (ev) => {
        ev.stopPropagation();
        hideEquippedTooltip();
        openValueMenu(editBtn, "Niveau", PET_LEVELS.niveaux.map(value => ({ value })), item.petLevel, setPetLevel);
      });
    } else {
      editBtn.textContent = "✎";
      editBtn.title = "Régler le jet / la forgemagie";
      editBtn.addEventListener("click", (ev) => {
        ev.stopPropagation();
        openItemDetail(uiSlot.id);
      });
    }
    el.appendChild(editBtn);

    const removeBtn = document.createElement("button");
    removeBtn.className = "remove-btn";
    removeBtn.textContent = "×";
    removeBtn.title = "Retirer";
    removeBtn.addEventListener("click", (ev) => {
      ev.stopPropagation();
      unequipSlot(uiSlot.id);
      renderPaperdoll();
      renderStats();
      if (activeUiSlot === uiSlot.id) closeSidePanel();
    });
    el.appendChild(removeBtn);
  } else {
    const lbl = document.createElement("div");
    lbl.className = "label";
    lbl.textContent = uiSlot.label;
    el.appendChild(lbl);
  }

  el.addEventListener("click", () => {
    hideEquippedTooltip();
    openBrowser(uiSlot.id);
  });
  return el;
}

/** Hover tooltip for an equipped slot: same effects-grid markup as the item browser cards. */
function showEquippedTooltip(anchorEl, item) {
  const tooltip = document.getElementById("equippedTooltip");
  tooltip.innerHTML = "";

  const name = document.createElement("div");
  name.className = "equipped-tooltip-name";
  name.textContent = item.name;
  tooltip.appendChild(name);

  const level = document.createElement("div");
  level.className = "equipped-tooltip-level";
  level.textContent = itemLevelText(item);
  tooltip.appendChild(level);

  const eff = document.createElement("div");
  eff.className = "item-effects";
  eff.innerHTML = effectsGridHtml(item.effects || [], { specialSpellName: item.specialSpellName, specialSpellDescription: item.specialSpellDescription });
  tooltip.appendChild(eff);
  if (item.fmRarete !== undefined) {
    const rar = document.createElement("div");
    rar.className = "item-effects fm-tooltip-rarete";
    const r = FM_RARETES[item.fmRarete];
    rar.innerHTML = `Rareté : <span style="color:${r.couleur}">${escapeHtml(r.nom)}</span> · Potentiel utilisé ${fmNum(item.fmSpent)} / ${item.fmMax}`;
    tooltip.appendChild(rar);
  }

  if (item.weaponRange !== undefined || item.apCost !== undefined) {
    const w = document.createElement("div");
    w.className = "item-effects";
    const bits = [];
    if (item.apCost !== undefined) bits.push(`${item.apCost} PA`);
    if (item.minRange !== undefined && item.weaponRange !== undefined) {
      bits.push(item.minRange === item.weaponRange ? `Portée ${item.weaponRange}` : `Portée ${item.minRange}-${item.weaponRange}`);
    }
    if (item.criticalHitProbability !== undefined) {
      if (item.criticalHitProbability > 0) {
        let crit = `Critique ${item.criticalHitProbability}%`;
        if (item.criticalHitBonus) crit += ` (+${item.criticalHitBonus} Dommages de base)`;
        bits.push(crit);
      } else {
        // Some weapons (e.g. Dagues de Srambad) can never critical-hit at all, not just
        // "0% by default" - say so explicitly rather than silently omitting the stat.
        bits.push("Pas de critique");
      }
    }
    if (item.maxCastPerTurn) bits.push(`${item.maxCastPerTurn} utilisation${item.maxCastPerTurn > 1 ? "s" : ""} par tour`);
    w.textContent = bits.join(" · ");
    tooltip.appendChild(w);
  }

  if (item.conditions && item.conditions.length) {
    const cond = document.createElement("div");
    cond.className = "item-conditions";
    cond.textContent = "Cond. : " + item.conditions.map(formatCondition).join(", ");
    tooltip.appendChild(cond);
  }

  tooltip.classList.remove("hidden");

  const anchorRect = anchorEl.getBoundingClientRect();
  const tipRect = tooltip.getBoundingClientRect();
  const margin = 8;
  let left = anchorRect.right + margin;
  if (left + tipRect.width > window.innerWidth - margin) {
    left = anchorRect.left - margin - tipRect.width;
  }
  left = Math.max(margin, Math.min(left, window.innerWidth - tipRect.width - margin));

  let top = anchorRect.top;
  top = Math.max(margin, Math.min(top, window.innerHeight - tipRect.height - margin));

  tooltip.style.left = `${left}px`;
  tooltip.style.top = `${top}px`;
}

function hideEquippedTooltip() {
  document.getElementById("equippedTooltip").classList.add("hidden");
}

// ---------- Side panel (item browser / item detail) ----------

function showSidePanel(which) {
  document.getElementById("browserEmpty").classList.toggle("hidden", which !== "empty");
  document.getElementById("browserContent").classList.toggle("hidden", which !== "list");
  document.getElementById("detailContent").classList.toggle("hidden", which !== "detail");
  document.getElementById("setsBrowserContent").classList.toggle("hidden", which !== "sets");
}

function closeSidePanel() {
  activeUiSlot = null;
  showSidePanel("empty");
  renderPaperdoll();
}

function openBrowser(uiSlotId, category) {
  const uiSlot = UI_SLOTS.find(s => s.id === uiSlotId);
  const choices = SLOT_CATEGORY_CHOICES[uiSlot.dataSlot];
  if (choices && !category) {
    openCategoryPicker(uiSlot, choices);
    return;
  }
  activeUiSlot = uiSlotId;
  activeCategory = category || uiSlot.dataSlot;
  showSidePanel("list");
  document.getElementById("browserTitle").textContent = CATEGORY_LABELS[activeCategory] || uiSlot.label;
  document.getElementById("searchInput").value = "";
  document.getElementById("levelMinInput").value = "";
  document.getElementById("levelMaxInput").value = getCharLevel();
  document.getElementById("sortSelect").value = "level-desc";
  renderStatFilterChips();
  renderItemList();
  renderCurrentlyEquipped();
  renderPaperdoll();
}

// Shows the item currently equipped in the browsed slot next to the browser title,
// so it's easy to compare against while scrolling alternatives. Not shown for the
// dofus/trophée group since there are 6 slots and no single one to compare against.
function renderCurrentlyEquipped() {
  const el = document.getElementById("currentlyEquipped");
  if (!el) return;
  const uiSlot = UI_SLOTS.find(s => s.id === activeUiSlot);
  const item = uiSlot && uiSlot.group !== "dofus" ? equipped[activeUiSlot] : null;

  if (!item) {
    el.classList.add("hidden");
    el.innerHTML = "";
    return;
  }

  el.classList.remove("hidden");
  el.innerHTML = "";

  const label = document.createElement("div");
  label.className = "currently-equipped-label";
  label.textContent = "Actuellement équipé";
  el.appendChild(label);

  const card = document.createElement("div");
  card.className = "currently-equipped-card";
  card.appendChild(itemIconEl(item, "🎒", "item-icon"));

  const body = document.createElement("div");
  body.className = "currently-equipped-body";

  const head = document.createElement("div");
  head.className = "currently-equipped-head";
  const name = document.createElement("div");
  name.className = "currently-equipped-name";
  name.textContent = `${item.name} (${itemLevelText(item)})`;
  head.appendChild(name);

  body.appendChild(head);
  if (item.effects && item.effects.length) {
    const eff = document.createElement("div");
    eff.className = "item-effects";
    eff.innerHTML = effectsGridHtml(item.effects || [], { specialSpellName: item.specialSpellName, specialSpellDescription: item.specialSpellDescription });
    body.appendChild(eff);
  }
  card.appendChild(body);
  el.appendChild(card);
}

function openCategoryPicker(uiSlot, choices) {
  document.getElementById("categoryPickerTitle").textContent = uiSlot.label;
  const body = document.getElementById("categoryPickerBody");
  body.innerHTML = "";
  for (const choice of choices) {
    const btn = document.createElement("button");
    btn.type = "button";
    btn.className = "category-choice-btn";
    const icon = choice.icons
      ? `<span class="category-choice-icon category-choice-icons">${choice.icons.map(src => `<img src="${src}" alt="">`).join("")}</span>`
      : `<img class="category-choice-icon" src="${choice.icon}" alt="">`;
    btn.innerHTML = `${icon}<span>${escapeHtml(choice.label)}</span>`;
    btn.addEventListener("click", () => {
      closeCategoryPicker();
      openBrowser(uiSlot.id, choice.key);
    });
    body.appendChild(btn);
  }
  document.getElementById("categoryPickerOverlay").classList.remove("hidden");
}

function closeCategoryPicker() {
  document.getElementById("categoryPickerOverlay").classList.add("hidden");
}

function renderItemList() {
  if (!activeUiSlot || document.getElementById("browserContent").classList.contains("hidden")) return;
  updateHiddenButtonsLabel();
  const listEl = document.getElementById("itemList");
  const search = document.getElementById("searchInput").value.trim().toLowerCase();
  const sort = document.getElementById("sortSelect").value;
  const charLevel = getCharLevel();
  const levelMin = parseInt(document.getElementById("levelMinInput").value, 10);
  const levelMax = parseInt(document.getElementById("levelMaxInput").value, 10);

  let list;
  if (activeCategory === "trophee" || activeCategory === "prysmaradite" || activeCategory === "dofus") list = (ITEMS_BY_SLOT.get("dofus") || []).filter(i => dofusCategory(i) === activeCategory);
  else if (activeCategory === "familiersTous") list = (ITEMS_BY_SLOT.get("familier") || []).slice();
  else if (activeCategory === "monture") list = (ITEMS_BY_SLOT.get("familier") || []).filter(isMonture);
  else if (activeCategory === "montilier") list = (ITEMS_BY_SLOT.get("familier") || []).filter(isMontilier);
  else if (activeCategory === "familier") list = (ITEMS_BY_SLOT.get("familier") || []).filter(i => !isMonture(i) && !isMontilier(i));
  else list = (ITEMS_BY_SLOT.get(activeCategory) || []).slice();
  list = list.map(i => petAtLevel(i, petLevel));   // compared at the level chosen for the pet worn
  list = list.filter(i => !hiddenItemIds.has(i.id));
  if (search) list = list.filter(i => i.name.toLowerCase().includes(search));
  if (!isNaN(levelMin)) list = list.filter(i => i.level >= levelMin);
  if (!isNaN(levelMax)) list = list.filter(i => i.level <= levelMax);
  list = list.filter(itemMatchesStatFilters);
  if (itemNoPanoFilterActive) list = list.filter(i => !i.itemSetId || i.itemSetId <= 0);
  if (itemWithPanoFilterActive) list = list.filter(i => i.itemSetId && i.itemSetId > 0);

  if (sort === "level-asc") list.sort((a, b) => a.level - b.level || byName(a, b));
  else if (sort === "level-desc") list.sort((a, b) => b.level - a.level || byName(a, b));
  else list.sort((a, b) => a.name.localeCompare(b.name));

  listEl.innerHTML = "";
  if (list.length === 0) {
    listEl.innerHTML = '<div class="stat-empty">Aucun objet trouvé.</div>';
    return;
  }

  const equippedItem = equipped[activeUiSlot];
  const frag = document.createDocumentFragment();
  for (const item of list) {
    frag.appendChild(renderItemCard(item, equippedItem && equippedItem.id === item.id, charLevel));
  }
  listEl.appendChild(frag);
}

function renderItemCard(item, isEquipped, charLevel) {
  const card = document.createElement("div");
  card.className = "item-card" + (isEquipped ? " equipped" : "") + (item.level > charLevel ? " over-level" : "");

  const row = document.createElement("div");
  row.className = "item-card-row";
  row.appendChild(itemIconEl(item, "🎒", "item-icon"));

  const body = document.createElement("div");
  body.className = "item-card-body";

  const head = document.createElement("div");
  head.className = "item-card-head";
  head.innerHTML = `<span class="name"></span><span class="item-card-head-right"><span class="level">${itemLevelText(item)}</span></span>`;
  head.querySelector(".name").textContent = item.name + idSuffix(item.id);
  const hideBtn = document.createElement("button");
  hideBtn.type = "button";
  hideBtn.className = "hide-btn";
  hideBtn.title = "Cacher cet objet";
  hideBtn.textContent = "Cacher";
  hideBtn.addEventListener("click", (ev) => {
    ev.stopPropagation();
    hiddenItemIds.add(item.id);
    saveHidden();
    renderItemList();
  });
  head.querySelector(".item-card-head-right").appendChild(hideBtn);
  body.appendChild(head);

  if ((item.effects && item.effects.length) || item.specialSpellDescription) {
    const eff = document.createElement("div");
    eff.className = "item-effects";
    eff.innerHTML = effectsGridHtml(item.effects || [], { specialSpellName: item.specialSpellName, specialSpellDescription: item.specialSpellDescription });
    body.appendChild(eff);
  }

  if (item.weaponRange !== undefined || item.apCost !== undefined) {
    const w = document.createElement("div");
    w.className = "item-effects";
    const bits = [];
    if (item.apCost !== undefined) bits.push(`${item.apCost} PA`);
    if (item.minRange !== undefined && item.weaponRange !== undefined) {
      bits.push(item.minRange === item.weaponRange ? `Portée ${item.weaponRange}` : `Portée ${item.minRange}-${item.weaponRange}`);
    }
    if (item.criticalHitProbability !== undefined) {
      // On this server criticalHitProbability is a direct percentage, not a "1 in N"
      // denominator (confirmed against the real in-game tooltip: "Critique 20%").
      if (item.criticalHitProbability > 0) {
        let crit = `Critique ${item.criticalHitProbability}%`;
        if (item.criticalHitBonus) crit += ` (+${item.criticalHitBonus} Dommages de base)`;
        bits.push(crit);
      } else {
        // Some weapons (e.g. Dagues de Srambad) can never critical-hit at all, not just
        // "0% by default" - say so explicitly rather than silently omitting the stat.
        bits.push("Pas de critique");
      }
    }
    if (item.maxCastPerTurn) bits.push(`${item.maxCastPerTurn} utilisation${item.maxCastPerTurn > 1 ? "s" : ""} par tour`);
    w.textContent = bits.join(" · ");
    body.appendChild(w);
  }

  if (item.conditions && item.conditions.length) {
    const cond = document.createElement("div");
    cond.className = "item-conditions";
    cond.textContent = "Cond. : " + item.conditions.map(formatCondition).join(", ");
    body.appendChild(cond);
  }

  row.appendChild(body);
  card.appendChild(row);

  const set = item.itemSetId && item.itemSetId > 0 ? SETS_BY_ID.get(item.itemSetId) : null;

  // Every item can be sent to the atelier: it shows where the item is obtained.
  const setRow = document.createElement("div");
  setRow.className = "set-badge";

  if (set) {
    const setLabel = document.createElement("span");
    setLabel.textContent = `📦 ${set.name} (${set.itemIds.length} pièces)`;
    setRow.appendChild(setLabel);
  }

  const actions = document.createElement("div");
  actions.className = "set-badge-actions";

  const atelierBtn = document.createElement("button");
  atelierBtn.type = "button";
  atelierBtn.className = "secondary atelier-send-btn";
  atelierBtn.title = "Envoyer en atelier";
  const atelierImg = document.createElement("img");
  atelierImg.src = "icons/ui/atelier.png";
  atelierImg.alt = "";
  atelierBtn.appendChild(atelierImg);
  atelierBtn.addEventListener("click", (ev) => {
    ev.stopPropagation();
    addItemToAtelier(item.id);
  });
  actions.appendChild(atelierBtn);
  const cost = exchangeCostEl(item);
  if (cost) actions.appendChild(cost);

  if (set) {
    const previewBtn = document.createElement("button");
    previewBtn.type = "button";
    previewBtn.className = "secondary";
    previewBtn.textContent = "Panoplie";
    previewBtn.addEventListener("click", (ev) => {
      ev.stopPropagation();
      openSetPreview(item.itemSetId);
    });
    actions.appendChild(previewBtn);

    const setBtn = document.createElement("button");
    setBtn.type = "button";
    setBtn.textContent = "Équiper la panoplie";
    setBtn.addEventListener("click", (ev) => {
      ev.stopPropagation();
      equipEntireSet(item.itemSetId);
    });
    actions.appendChild(setBtn);
  }

  setRow.appendChild(actions);
  card.appendChild(setRow);

  card.addEventListener("click", () => {
    const activeSlot = UI_SLOTS.find(s => s.id === activeUiSlot);
    const targetSlot = (activeSlot && activeSlot.dataSlot === item.slot)
      ? resolveEquipTargetSlot(activeUiSlot)
      : findUiSlotForItem(item);
    if (!targetSlot) return;
    unequipSlot(targetSlot);
    equipped[targetSlot] = petAtLevel(item, petLevel);
    saveEquipped();
    renderPaperdoll();
    renderItemList();
    renderPaPmList();
    renderCurrentlyEquipped();
    renderStats();
  });

  return card;
}

// For grouped slots (the 6 dofus/trophée slots), equipping a new item while the
// clicked slot is already filled goes to the next empty slot in the group instead
// of overwriting it - only falls back to overwriting once the whole group is full.
function resolveEquipTargetSlot(uiSlotId) {
  const uiSlot = UI_SLOTS.find(s => s.id === uiSlotId);
  if (uiSlot.group && equipped[uiSlotId]) {
    const groupSlotIds = UI_SLOTS.filter(s => s.group === uiSlot.group).map(s => s.id);
    const emptySlot = groupSlotIds.find(id => !equipped[id]);
    if (emptySlot) return emptySlot;
  }
  return uiSlotId;
}

/** Same idea as resolveEquipTargetSlot, but derived from the item's own slot type instead
    of a currently-open single-slot browser - needed for cross-slot lists like Item PA/PM,
    where there's no one "active slot" the click could otherwise fall back to. */
function findUiSlotForItem(item) {
  const candidates = UI_SLOTS.filter(s => s.dataSlot === item.slot);
  if (candidates.length === 0) return null;
  const emptySlot = candidates.find(s => !equipped[s.id]);
  return (emptySlot || candidates[0]).id;
}

// ---------- Item detail (roll + forgemagie editor) ----------

function openItemDetail(uiSlotId) {
  if (!equipped[uiSlotId]) return;
  activeUiSlot = uiSlotId;
  showSidePanel("detail");
  renderDetail(uiSlotId);
  renderPaperdoll();
}

function renderDetail(uiSlotId) {
  const item = equipped[uiSlotId];
  if (!item) { closeSidePanel(); return; }
  const uiSlot = UI_SLOTS.find(s => s.id === uiSlotId);

  const titleEl = document.getElementById("detailTitle");
  titleEl.innerHTML = "";
  const titleIcon = itemIconEl(item, uiSlot.icon, "detail-title-icon");
  titleEl.appendChild(titleIcon);
  const titleText = document.createElement("span");
  titleText.textContent = `${uiSlot.label} — ${item.name}`;
  titleEl.appendChild(titleText);

  const body = document.getElementById("detailBody");
  body.innerHTML = "";

  const effSection = document.createElement("div");
  effSection.className = "detail-section";
  effSection.innerHTML = "<h3>Effets de l'objet (jet)</h3>";

  // A weapon shows its lines as worn (a forgemagie potion turns its Neutral damage into an element).
  const effects = fmItemAsWorn(uiSlotId, item).effects || [];
  const { applied: fmApplied, extra: fmExtra } = fmRunePlacement(uiSlotId, effects);
  if (effects.length === 0) {
    const none = document.createElement("div");
    none.className = "stat-empty";
    none.textContent = "Cet objet n'a pas d'effet.";
    effSection.appendChild(none);
  }

  effects.forEach((effect, idx) => {
    const isRanged = effect.min !== undefined && effect.max !== undefined && effect.min !== effect.max;
    const row = document.createElement("div");

    if (isRanged) {
      row.className = "roll-row";
      const stored = rollOverrides[uiSlotId] && rollOverrides[uiSlotId][idx];
      const defaultVal = stored !== undefined ? stored : effect.max;

      const labelSpan = document.createElement("span");
      labelSpan.className = "roll-label";
      const rollIcon = effectLineIcon(effect.label, effect.effectId);
      labelSpan.innerHTML = (rollIcon ? `<span class="stat-icon">${rollIcon}</span>` : "") + escapeHtml(stripSign(effect.label)) + " ";
      const rangeSpan = document.createElement("span");
      rangeSpan.className = "roll-range";
      rangeSpan.textContent = `(${effect.min} à ${effect.max})`;
      labelSpan.appendChild(rangeSpan);
      row.appendChild(labelSpan);

      const input = document.createElement("input");
      input.type = "number";
      input.value = defaultVal;
      input.addEventListener("change", () => {
        // No min/max clamp: the theoretical roll bounds are shown as a hint next to the
        // label, but the user must be free to test any value (e.g. hypothetical/future
        // gear, or checking a stat past its normal cap), not just the item's real range.
        let v = parseInt(input.value, 10);
        if (isNaN(v)) v = defaultVal;
        input.value = v;
        if (!rollOverrides[uiSlotId]) rollOverrides[uiSlotId] = {};
        rollOverrides[uiSlotId][idx] = v;
        saveCustomization();
        renderStats();
      });
      row.appendChild(input);
    } else {
      row.className = "fixed-effect-row";
      const fixedIcon = effectLineIcon(effect.label, effect.effectId);
      row.innerHTML = (fixedIcon ? `<span class="stat-icon">${fixedIcon}</span>` : "") + escapeHtml(effectPlainText(effect));
    }
    // Forgemagie on this line: "+20 (forgemagie)" (or the malus it reduces) next to the roll.
    const fmPart = fmApplied.get(idx);
    if (fmPart) {
      const tag = document.createElement("span");
      tag.className = "fm-line-bonus";
      tag.textContent = `${fmPart > 0 ? "+" : "−"}${Math.abs(fmPart)} (forgemagie)`;
      (row.querySelector(".roll-label") || row).appendChild(tag);
    }
    effSection.appendChild(row);
  });
  // Runes of a bonus the item does not have: new lines.
  for (const extra of fmExtra) {
    const row = document.createElement("div");
    row.className = "fixed-effect-row fm-line-new";
    const icon = effectLineIcon(extra.label, extra.effectId);
    row.innerHTML = (icon ? `<span class="stat-icon">${icon}</span>` : "") + escapeHtml(`+${extra.value} ${extra.label}`) + ' <span class="fm-line-bonus">(forgemagie)</span>';
    effSection.appendChild(row);
  }
  body.appendChild(effSection);

  const fmSection = document.createElement("div");
  fmSection.className = "detail-section";
  fmSection.innerHTML = "<h3>Forgemagie</h3>";

  // Entries saved before the forgemagie redesign (2.73 manual effects, Stasis runes): shown so they can be removed,
  // and no longer counted (computeItemStats) - they do not exist in game any more.
  const fmList = document.createElement("div");
  fmList.className = "fm-list";
  (forgemagie[uiSlotId] || []).forEach((fm, idx) => {
    if (isFmEntry(fm)) return;
    const row = document.createElement("div");
    row.className = "fm-row fm-row-old";
    const span = document.createElement("span");
    span.textContent = `${fm.value >= 0 ? "+" : ""}${fm.value} ${fm.label} (ancienne forgemagie, non comptée)`;
    row.appendChild(span);
    const rm = document.createElement("button");
    rm.textContent = "×";
    rm.title = "Retirer cet effet";
    rm.addEventListener("click", () => {
      forgemagie[uiSlotId].splice(idx, 1);
      saveCustomization();
      renderDetail(uiSlotId);
      renderPaperdoll();
      renderStats();
    });
    row.appendChild(rm);
    fmList.appendChild(row);
  });
  if (fmList.children.length) fmSection.appendChild(fmList);

  if (!FM_TYPES.has(item.typeId)) {
    const no = document.createElement("div");
    no.className = "stat-empty";
    no.textContent = "Cet objet ne se forgemage pas : seuls les coiffes, capes, amulettes, anneaux, ceintures, bottes, boucliers et armes ont une Rareté et un Potentiel.";
    fmSection.appendChild(no);
    body.appendChild(fmSection);
    return;
  }

  const state = fmState(uiSlotId);
  const commit = () => {
    fmSave(uiSlotId, state);
    saveCustomization();
    renderDetail(uiSlotId);
    renderPaperdoll();
    renderStats();
  };

  // Rarity: sets the Potentiel maximum (the builder assumes the item was filled to it by sacrifices).
  const rarRow = document.createElement("div");
  rarRow.className = "fm-rune-row";
  const rarTitle = document.createElement("span");
  rarTitle.className = "fm-rune-title";
  rarTitle.textContent = "Rareté";
  rarRow.appendChild(rarTitle);
  const rarSelect = document.createElement("select");
  FM_RARETES.forEach((r, i) => {
    const o = document.createElement("option");
    o.value = String(i);
    o.textContent = `${r.nom} (Potentiel max ${fmPotentielMax(item.level, i)})`;
    rarSelect.appendChild(o);
  });
  rarSelect.value = String(state.rarete);
  rarSelect.style.color = FM_RARETES[state.rarete].couleur;
  rarSelect.addEventListener("change", () => { state.rarete = parseInt(rarSelect.value, 10) || 0; commit(); });
  rarRow.appendChild(rarSelect);
  fmSection.appendChild(rarRow);

  const max = fmPotentielMax(item.level, state.rarete);
  const spent = fmSpent(state);
  const pot = document.createElement("div");
  pot.className = "fm-potentiel" + (spent > max ? " fm-over" : "");
  pot.innerHTML = `<span>Potentiel utilisé : <b>${fmNum(spent)}</b> / ${max}</span><span>reste ${fmNum(Math.max(0, max - spent))}</span>`;
  const bar = document.createElement("div");
  bar.className = "fm-bar";
  const fill = document.createElement("div");
  fill.style.width = `${Math.min(100, max ? (spent / max) * 100 : 0)}%`;
  bar.appendChild(fill);
  pot.appendChild(bar);
  fmSection.appendChild(pot);
  if (spent > max) {
    const warn = document.createElement("div");
    warn.className = "fm-warn";
    warn.textContent = "Plus de Potentiel dépensé que le maximum de l'objet : impossible en jeu.";
    fmSection.appendChild(warn);
  }

  // Weapons: element-change potion (no Potentiel cost, allowed with an exo PA / PM).
  if (FM_WEAPON_TYPES.has(item.typeId)) {
    const potRow = document.createElement("div");
    potRow.className = "fm-rune-row";
    const potTitle = document.createElement("span");
    potTitle.className = "fm-rune-title";
    potTitle.textContent = "Potion";
    potRow.appendChild(potTitle);
    const potSelect = document.createElement("select");
    const hasNeutral = (item.effects || []).some(e => e.effectId === 100);
    const none = document.createElement("option");
    none.value = "";
    none.textContent = hasNeutral ? "— Aucune (dommages Neutre) —" : "— Aucune (pas de dommages Neutre) —";
    potSelect.appendChild(none);
    if (hasNeutral) {
      FM_POTIONS.forEach((p, i) => {
        const o = document.createElement("option");
        o.value = String(i);
        o.textContent = `${p.nom} : Neutre → ${p.element} (${p.pourcent} %)`;
        potSelect.appendChild(o);
      });
    }
    potSelect.value = state.potion == null ? "" : String(state.potion);
    potSelect.disabled = !hasNeutral;
    potSelect.addEventListener("change", () => { state.potion = potSelect.value === "" ? null : parseInt(potSelect.value, 10); commit(); });
    potRow.appendChild(potSelect);
    fmSection.appendChild(potRow);
  }

  // Runes: always succeed; cost = gain × weight; max per item; PA / PM / PO / Invocation rules.
  const table = document.createElement("div");
  table.className = "fm-runes";
  const head = document.createElement("div");
  head.className = "fm-rune-line fm-rune-head";
  head.innerHTML = "<span>Rune</span><span>Gain</span><span>Coût</span><span>Nombre</span>";
  table.appendChild(head);
  for (const rune of FM_RUNES) {
    const n = state.runes[rune.key] || 0;
    const line = document.createElement("div");
    line.className = "fm-rune-line" + (n > 0 ? " fm-rune-used" : "");
    const why = fmRefus(uiSlotId, item, state, rune);
    const icon = effectLineIcon(rune.label, rune.effectId);
    line.innerHTML = `<span class="fm-rune-name">${escapeHtml(rune.nom)}</span>`
      + `<span>${icon ? `<span class="stat-icon">${icon}</span>` : ""}+${rune.points} ${escapeHtml(rune.label)}</span>`
      + `<span>${fmNum(rune.points * rune.poids)}</span>`;
    const ctl = document.createElement("span");
    ctl.className = "fm-count";
    const minus = document.createElement("button");
    minus.textContent = "−";
    minus.disabled = n <= 0;
    minus.addEventListener("click", () => { state.runes[rune.key] = n - 1; commit(); });
    const val = document.createElement("span");
    val.textContent = `${n} / ${rune.max}`;
    const plus = document.createElement("button");
    plus.textContent = "+";
    plus.disabled = !!why;
    if (why) plus.title = why;
    plus.addEventListener("click", () => { state.runes[rune.key] = n + 1; commit(); });
    ctl.append(minus, val, plus);
    line.appendChild(ctl);
    table.appendChild(line);
  }
  fmSection.appendChild(table);

  const orbe = document.createElement("button");
  orbe.className = "fm-orbe";
  orbe.textContent = "Orbe régénérant magistral : retirer toutes les runes";
  orbe.disabled = Object.values(state.runes).every(v => !v);
  orbe.addEventListener("click", () => { state.runes = {}; commit(); });
  fmSection.appendChild(orbe);

  const exoWarn = fmExoConflicts(uiSlotId);
  if (exoWarn) {
    const w = document.createElement("div");
    w.className = "fm-warn";
    w.textContent = exoWarn;
    fmSection.appendChild(w);
  }
  body.appendChild(fmSection);
}

// ---------- Forgemagie (redesign of 2026-12-14, Jondo: Nos ajouts\donnees\forgemagie.json) ----------
// Items drop at their perfect roll with a rarity; runes always succeed and spend the item's Potentiel
// (gain × weight), each rune has a maximum per item. Keep these tables equal to the game's.
const FM_TYPES = new Set([1, 9, 10, 11, 16, 17, 82, 2, 3, 4, 5, 6, 7, 8, 19, 21, 22, 114, 271]);
const FM_WEAPON_TYPES = new Set([2, 3, 4, 5, 6, 7, 8, 19, 21, 22, 114, 271]);
const FM_RARETES = [
  { nom: "Classique", couleur: "#4DA3FF" },
  { nom: "Mythique", couleur: "#3FD15A" },
  { nom: "Légendaire", couleur: "#FF9A1F" },
];
/** [highest item level of the band, [classique, mythique, légendaire]] */
const FM_POTENTIEL = [[60, [5, 10, 15]], [150, [10, 15, 20]], [Infinity, [20, 25, 30]]];
const FM_RUNES = [
  ["vi", "Vi", 125, "Vitalité", 25, 0.2, 4],
  ["fo", "Fo", 118, "Force", 5, 1, 4],
  ["ine", "Ine", 126, "Intelligence", 5, 1, 4],
  ["age", "Age", 119, "Agilité", 5, 1, 4],
  ["cha", "Cha", 123, "Chance", 5, 1, 4],
  ["sa", "Sa", 124, "Sagesse", 5, 1, 4],
  ["pui", "Pui", 138, "Puissance", 4, 1.25, 4],
  ["piper", "Pi Per", 226, "Puissance (pièges)", 5, 1, 3],
  ["ini", "Ini", 174, "Initiative", 50, 0.1, 4],
  ["prospe", "Prospe", 176, "Prospection", 2, 2.5, 4],
  ["so", "So", 178, "Soin", 2, 5, 3],
  ["do", "Do", 112, "Dommage", 1, 10, 3],
  ["doneutre", "Do Neutre", 430, "Dommage Neutre", 1, 5, 4],
  ["doterre", "Do Terre", 422, "Dommage Terre", 1, 5, 4],
  ["dofeu", "Do Feu", 424, "Dommage Feu", 1, 5, 4],
  ["doair", "Do Air", 428, "Dommage Air", 1, 5, 4],
  ["doeau", "Do Eau", 426, "Dommage Eau", 1, 5, 4],
  ["docri", "Do Cri", 418, "Dommage Critiques", 1, 5, 4],
  ["dopou", "Do Pou", 414, "Dommage Poussée", 2, 2.5, 4],
  ["pi", "Pi", 225, "Dommage Pièges", 2, 2.5, 4],
  ["cri", "Cri", 115, "% Critique", 1, 10, 2],
  ["reneutre", "Ré Neutre", 244, "Résistance Neutre", 5, 1, 4],
  ["reterre", "Ré Terre", 240, "Résistance Terre", 5, 1, 4],
  ["refeu", "Ré Feu", 243, "Résistance Feu", 5, 1, 4],
  ["reair", "Ré Air", 242, "Résistance Air", 5, 1, 4],
  ["reeau", "Ré Eau", 241, "Résistance Eau", 5, 1, 4],
  ["repneutre", "Re Per Neutre", 214, "% Résistance Neutre", 1, 5, 3],
  ["repterre", "Re Per Terre", 210, "% Résistance Terre", 1, 5, 3],
  ["repfeu", "Re Per Feu", 213, "% Résistance Feu", 1, 5, 3],
  ["repair", "Re Per Air", 212, "% Résistance Air", 1, 5, 3],
  ["repeau", "Re Per Eau", 211, "% Résistance Eau", 1, 5, 3],
  ["repou", "Ré Pou", 416, "Résistance Poussée", 5, 1, 4],
  ["recri", "Ré Cri", 420, "Résistance Critiques", 5, 1, 4],
  ["retpa", "Ret PA", 410, "Retrait PA", 1, 5, 3],
  ["retpm", "Ret Pme", 412, "Retrait PM", 1, 5, 3],
  ["repa", "Ré PA", 160, "Esquive PA", 1, 5, 3],
  ["repm", "Ré Pme", 161, "Esquive PM", 1, 5, 3],
  ["tac", "Tac", 753, "Tacle", 1, 5, 4],
  ["fui", "Fui", 752, "Fuite", 1, 5, 4],
  ["gapa", "Ga Pa", 111, "PA", 1, 10, 1],
  ["gapm", "Ga Pme", 128, "PM", 1, 10, 1],
  ["po", "PO", 117, "Portée", 1, 10, 1],
  ["invo", "Invo", 182, "Invocation", 1, 10, 1],
].map(([key, nom, effectId, label, points, poids, max]) => ({ key, nom, effectId, label, points, poids, max }));
const FM_RUNES_BY_KEY = new Map(FM_RUNES.map(r => [r.key, r]));
/** Exo runes: never on an item that already has the bonus or its malus; one exo of each kind worn. */
const FM_EXO = { 111: { nom: "PA", ids: [111, 168] }, 128: { nom: "PM", ids: [128, 169] }, 117: { nom: "PO", ids: [117, 116] }, 182: { nom: "Invocation", ids: [182, 2990] } };
/** Ga Pa / Ga Pme: the only rune of the item, none before or after. */
const FM_ALONE = new Set(["gapa", "gapm"]);
const FM_POTIONS = [
  { nom: "Potion d'étincelle", element: "Feu", pourcent: 50 },
  { nom: "Potion de bruine", element: "Eau", pourcent: 50 },
  { nom: "Potion de courant d'air", element: "Air", pourcent: 50 },
  { nom: "Potion de secousse", element: "Terre", pourcent: 50 },
  { nom: "Potion d'incendie", element: "Feu", pourcent: 100 },
  { nom: "Potion de tsunami", element: "Eau", pourcent: 100 },
  { nom: "Potion d'ouragan", element: "Air", pourcent: 100 },
  { nom: "Potion de séisme", element: "Terre", pourcent: 100 },
];
const FM_ELEMENT_EFFECT = { Eau: 96, Terre: 97, Air: 98, Feu: 99 };

/** An entry of the new forgemagie (rune count, rarity, potion), as opposed to a pre-redesign one. */
function isFmEntry(fm) { return !!(fm && (fm.fmRune || fm.fmRarete !== undefined || fm.fmPotion !== undefined)); }

function fmPotentielMax(level, rarete) {
  const band = FM_POTENTIEL.find(([upTo]) => (level || 1) <= upTo);
  return band[1][rarete] || 0;
}

/** { rarete, potion, runes: {key: count} } of a slot, read from forgemagie[uiSlotId]; rarity Légendaire (2) unless chosen. */
function fmState(uiSlotId) {
  const state = { rarete: 2, potion: null, runes: {} };
  for (const fm of forgemagie[uiSlotId] || []) {
    if (fm.fmRarete !== undefined) state.rarete = fm.fmRarete;
    else if (fm.fmPotion !== undefined) state.potion = fm.fmPotion;
    else if (fm.fmRune && FM_RUNES_BY_KEY.has(fm.fmRune)) state.runes[fm.fmRune] = fm.count || 0;
  }
  return state;
}

/** Writes a slot's state back: rune entries carry label/value so computeItemStats adds them like any line. */
function fmSave(uiSlotId, state) {
  const kept = (forgemagie[uiSlotId] || []).filter(fm => !isFmEntry(fm));
  if (state.rarete !== 2) kept.push({ fmRarete: state.rarete });   // Légendaire by default (not stored)
  if (state.potion != null) kept.push({ fmPotion: state.potion });
  for (const rune of FM_RUNES) {
    const n = state.runes[rune.key] || 0;
    if (n > 0) kept.push({ fmRune: rune.key, count: n, label: rune.label, value: n * rune.points });
  }
  if (kept.length) forgemagie[uiSlotId] = kept;
  else delete forgemagie[uiSlotId];
}

function fmSpent(state) {
  let s = 0;
  for (const [key, n] of Object.entries(state.runes)) { const r = FM_RUNES_BY_KEY.get(key); if (r) s += r.points * r.poids * n; }
  return Math.round(s * 100) / 100;
}

function fmNum(v) { return String(Math.round(v * 100) / 100).replace(".", ","); }

/** Exo kinds (effect id 111/128/117/182) given by the runes of another worn slot. */
function fmExoKindsOf(uiSlotId) {
  const st = fmState(uiSlotId);
  return FM_RUNES.filter(r => FM_EXO[r.effectId] && st.runes[r.key] > 0).map(r => r.effectId);
}

/** Why one more of this rune is refused (same rules as the game), or "" when it can be added. */
function fmRefus(uiSlotId, item, state, rune) {
  const n = state.runes[rune.key] || 0;
  if (n >= rune.max) return `Maximum de ${rune.max} rune(s) ${rune.nom} sur un objet.`;
  const used = Object.entries(state.runes).filter(([, v]) => v > 0).map(([k]) => k);
  const alone = used.find(k => FM_ALONE.has(k));
  if (alone) return `${FM_RUNES_BY_KEY.get(alone).nom} doit rester la seule rune de l'objet.`;
  if (FM_ALONE.has(rune.key) && used.length) return `${rune.nom} doit être la seule rune de l'objet : retirez les autres (Orbe).`;
  const exo = FM_EXO[rune.effectId];
  if (exo && (item.effects || []).some(e => exo.ids.includes(e.effectId))) return `L'objet a déjà un bonus ou un malus ${exo.nom} : pas de rune ${rune.nom}.`;
  if (exo) {
    const other = Object.keys(equipped).find(s => s !== uiSlotId && equipped[s] && fmExoKindsOf(s).includes(rune.effectId));
    if (other) return `Un autre objet porté a déjà un exo ${exo.nom} (${equipped[other].name}) : un seul à la fois.`;
  }
  const cost = rune.points * rune.poids;
  const max = fmPotentielMax(item.level, state.rarete);
  if (fmSpent(state) + cost > max + 1e-9) return `Potentiel insuffisant (coût ${fmNum(cost)}, reste ${fmNum(Math.max(0, max - fmSpent(state)))}).`;
  return "";
}

/** Text when two worn items carry the same exo (possible with builds saved before the rules). */
function fmExoConflicts(uiSlotId) {
  const mine = fmExoKindsOf(uiSlotId);
  for (const k of mine) {
    const other = Object.keys(equipped).find(s => s !== uiSlotId && equipped[s] && fmExoKindsOf(s).includes(k));
    if (other) return `Deux objets portés avec un exo ${FM_EXO[k].nom} (${equipped[other].name}) : le jeu refuse d'équiper le second.`;
  }
  return "";
}

/**
 * Where each rune of a slot goes on the item's lines (same as the game): onto the line of the same effect, else it
 * shrinks the matching malus ("- Fuite" for a Fui rune), else a new line. applied: line index -> signed amount on it
 * (negative = malus reduced); extra: [{ effectId, label, value }] for the new lines.
 */
function fmRunePlacement(uiSlotId, effects) {
  const applied = new Map();
  const extra = [];
  const st = fmState(uiSlotId);
  for (const r of FM_RUNES) {
    const n = st.runes[r.key] || 0;
    if (!n) continue;
    const v = n * r.points;
    let i = effects.findIndex(e => e.effectId === r.effectId);
    if (i >= 0) { applied.set(i, (applied.get(i) || 0) + v); continue; }
    i = effects.findIndex(e => e.operator === "-" && stripSign(e.label) === stripSign(r.label));
    if (i >= 0) { applied.set(i, (applied.get(i) || 0) - v); continue; }
    extra.push({ effectId: r.effectId, label: r.label, value: v });
  }
  return { applied, extra };
}

/** The item as shown in its tooltip: potion, runes on their lines (highlighted), rarity and Potentiel. */
function fmItemForDisplay(uiSlotId, item) {
  const worn = fmItemAsWorn(uiSlotId, item);
  if (!worn || !FM_TYPES.has(worn.typeId)) return worn;
  const st = fmState(uiSlotId);
  const base = worn.effects || [];
  const { applied, extra } = fmRunePlacement(uiSlotId, base);
  const effects = [];
  base.forEach((e, idx) => {
    if (!applied.has(idx)) { effects.push(e); return; }
    const ov = e.min !== e.max && rollOverrides[uiSlotId] ? rollOverrides[uiSlotId][idx] : undefined;
    const roll = ov !== undefined ? ov : e.max;
    const amount = applied.get(idx);
    if (amount > 0) { const v = roll + amount; effects.push({ ...e, min: v, max: v, diceNum: v, diceSide: 0, fm: true }); return; }
    const left = roll + amount;   // malus reduced by the rune
    if (left > 0) effects.push({ ...e, min: left, max: left, diceNum: left, diceSide: 0, fm: true });
    else if (left < 0) {
      const r = FM_RUNES.find(x => stripSign(x.label) === stripSign(e.label));
      effects.push({ effectId: r ? r.effectId : e.effectId, label: r ? r.label : stripSign(e.label), operator: "+", min: -left, max: -left, diceNum: -left, diceSide: 0, fm: true });
    }
  });
  for (const x of extra) effects.push({ effectId: x.effectId, label: x.label, operator: "+", min: x.value, max: x.value, diceNum: x.value, diceSide: 0, fm: true });
  return { ...worn, effects, fmRarete: st.rarete, fmSpent: fmSpent(st), fmMax: fmPotentielMax(worn.level, st.rarete) };
}

/** The item as worn: a weapon's Neutral damage lines turned into the potion's element (same rounding as the server). */
function fmItemAsWorn(uiSlotId, item) {
  if (!item) return item;
  const state = fmState(uiSlotId);
  if (state.potion == null || !FM_WEAPON_TYPES.has(item.typeId)) return item;
  const p = FM_POTIONS[state.potion];
  const part = v => (v <= 0 ? 0 : Math.max(1, Math.round(v * p.pourcent / 100)));
  const effects = (item.effects || []).map(e => e.effectId !== 100 ? e : {
    ...e, effectId: FM_ELEMENT_EFFECT[p.element], label: `(dommages ${p.element})`, min: part(e.min), max: part(e.max),
    diceNum: part(e.diceNum || 0), diceSide: e.diceSide ? part(e.diceSide) : 0,
  });
  return { ...item, effects };
}

// Familiers, montiliers and mounts: their bonuses follow their own level (20-100), picked with the star of their slot
// (petAtLevel, data/familiers.json); the item worn already carries the values of that level, so it is shown and totaled
// like any other item.

function effectPlainText(effect) {
  if (effect.operator === "/") return effect.label; // spell text line (state, summon, shield...): the sentence is complete
  const negative = effect.operator === "-";
  const sign = negative ? "-" : "+";
  return `${sign}${effectValueText(effect)} ${stripSign(effect.label)}`;
}

function effectValueText(effect) {
  if (effect.min !== undefined && effect.max !== undefined && effect.min !== effect.max) {
    return `${effect.min} à ${effect.max}`;
  }
  const v = effect.value !== undefined ? effect.value : (effect.min !== undefined ? effect.min : effect.max);
  return v !== undefined ? String(v) : "";
}

// Raw weapon damage/vol-de-vie lines are colored by their element (matching the
// elemental characteristic each one borrows its icon from), not a single flat blue.
const WEAPON_ELEMENT_CLASS = { "Terre": "weapon-terre", "Feu": "weapon-feu", "Eau": "weapon-eau", "Air": "weapon-air", "Neutre": "weapon-neutre" };

function weaponEffectClass(label) {
  for (const [element, cls] of Object.entries(WEAPON_ELEMENT_CLASS)) {
    if (label.includes(element)) return cls;
  }
  return "weapon"; // no element in the label (e.g. "(PV rendus)") - flat blue fallback
}

function effectHtml(effect) {
  // Spell text line (WawaSync: operator "/" = the client's whole sentence - state, summon, shield, teleport...).
  if (effect.operator === "/") return `<span class="eff pos">${escapeHtml(effect.label)}</span>`;
  // Weapon "lost AP" effect: shown as "-1 PA" (matching what it actually does to the
  // target) rather than the raw "+1 (Retrait PA)" the underlying label/operator imply.
  // Its own darker blue keeps it visually distinct from the "Eau" damage/vol lines.
  if (effect.label === "(Retrait PA)") {
    return `<span class="eff weapon-pa">-${effectValueText(effect)} PA</span>`;
  }
  // 2026-12-14 user request: the weapon's own PM removal (effect 127, label "- PM" without operator, unlike the -PM
  // malus 169) reads like the AP one ("-1 PM"); an AP/MP steal reads "-1 PM (vol)"; pushback / pull read
  // "Repousse de 2 cases" / "Attire de 1 case" instead of "2 Repousse de case".
  if (effect.effectId === 127 && effect.operator !== "-") {
    return `<span class="eff weapon-pa">-${effectValueText(effect)} PM</span>`;
  }
  if (effect.label === "(Vole PM)" || effect.label === "(Vole PA)") {
    return `<span class="eff weapon-pa">-${effectValueText(effect)} ${effect.label === "(Vole PM)" ? "PM" : "PA"} (vol)</span>`;
  }
  if (effect.label === "(Repousse de case)" || effect.label === "(Attire de case)") {
    const n = effectValueText(effect);
    const plural = !(effect.min === 1 && effect.max === 1);
    const verb = effect.label === "(Repousse de case)" ? "Repousse" : "Attire";
    return `<span class="eff ${weaponEffectClass(effect.label)}">${verb} de ${n} case${plural ? "s" : ""}</span>`;
  }
  const negative = effect.operator === "-";
  const isWeapon = isWeaponEffect(effect.label);
  const cls = isWeapon ? weaponEffectClass(effect.label) : (negative ? "neg" : "pos");
  let label = stripSign(effect.label);
  // Weapon-roll labels are always parenthesized ("(dommages Terre)", "(vol Feu)",
  // "(PV rendus)") to drive isWeaponEffect() detection - the parens aren't needed once
  // the color already marks them as distinct from real characteristics.
  if (isWeapon && label.startsWith("(") && label.endsWith(")")) {
    label = label.slice(1, -1);
  }
  const valueText = effectValueText(effect);
  // Weapon rolls skip the leading "+" too - "8 à 14 dommages Air", not "+8 à 14".
  const sign = isWeapon ? "" : (negative ? "-" : "+");
  return `<span class="eff ${cls}">${sign}${valueText} ${escapeHtml(label)}</span>`;
}

/** Raw weapon damage/steal/heal-return rolls, e.g. "(dommages Air)", "(vol Terre)", "(PV rendus)" - Category=2 in the game data, always parenthesized. */
function isWeaponEffect(label) {
  return (label || "").trim().startsWith("(");
}

/**
 * Like isWeaponEffect, but also true for "- PM" (effect id 127, Category=2 - the same
 * weapon-roll bucket as the parenthesized ones, a weapon's own "costs -1 PM to use"
 * malus that just never got the parens in its label). Used ONLY for the item-card
 * tooltip's weapon-vs-stats divider placement (2026-09-25 user request) - NOT for
 * isWeaponEffect's other call sites (Statistiques totales, build comparison), where
 * "- PM" must keep counting as a real persistent stat, unlike a one-off damage roll.
 */
function isWeaponBlockEffect(label) {
  const l = (label || "").trim();
  return l.startsWith("(") || l === "- PM";
}

/** Icon of an effect line: the one the client gives to that effect id, else the one of the statistic it names. */
function effectLineIcon(label, effectId) {
  return gameIcon(GAME_ICONS[effectId]) || statIcon(stripSign(label || ""));
}

function effectLineHtml(effect) {
  const icon = effectLineIcon(effect.label, effect.effectId);
  const iconHtml = icon ? `<span class="stat-icon">${icon}</span>` : "";
  // A line changed or added by forgemagie (fmItemForDisplay) is highlighted.
  return `<span class="eff-line${effect.fm ? " eff-fm" : ""}">${iconHtml}${effectHtml(effect)}</span>`;
}

const SPECIAL_SPELL_STAR_ICON = gameIcon("dmgSort");

function specialSpellLineHtml(name, description) {
  if (!description) return "";
  // Client spell texts carry HTML (<br/> line breaks, &lt;/&gt; for a literal < or >) - e.g. the Rubilax rune.
  const plain = description.replace(/<br\s*\/?>/gi, " ").replace(/&lt;/g, "<").replace(/&gt;/g, ">");
  const text = name ? `${name} : ${plain}` : plain;
  // Real line breaks (artifact descriptions) stay line breaks.
  return `<span class="eff-line eff-line-spell"><span class="stat-icon">${SPECIAL_SPELL_STAR_ICON}</span><span class="eff spell">${escapeHtml(text).replace(/\n/g, "<br>")}</span></span>`;
}

const WEAPON_DIVIDER_HTML = '<hr class="eff-weapon-divider">';

/**
 * Inserts the weapon/stats divider into one column's line array, if the weapon/stat
 * boundary (a global index into the full effect list) falls strictly inside this
 * column's own [start, start+lines.length) range. No-op if the whole column is one
 * side of the boundary (all weapon lines, or none).
 */
function insertWeaponDivider(colLines, colStart, boundaryIndex) {
  const local = boundaryIndex - colStart;
  if (local > 0 && local < colLines.length) {
    const result = colLines.slice();
    result.splice(local, 0, WEAPON_DIVIDER_HTML);
    return result;
  }
  return colLines;
}

/**
 * Stable-partitions an effect list so every raw weapon damage/vol/AP-loss roll
 * (isWeaponEffect) comes first, in its original relative order, followed by the
 * item's real stats, also in their original relative order. The export usually
 * already lists weapon rolls first, but not always (varies per weapon row) - this
 * makes the builder's display consistent regardless of that raw ordering.
 */
function weaponEffectsFirst(effects) {
  const weapon = [], rest = [];
  for (const e of effects) (isWeaponBlockEffect(e.label) ? weapon : rest).push(e);
  return weapon.concat(rest);
}

/**
 * Renders an effect list as a 2-column layout: fills the left column top-to-bottom,
 * then the right column, keeping the same number of rows per column (the right
 * column gets one fewer line when the count is odd). Used for item/panoplie effect
 * displays - NOT the FM panel, which stays a single column for readability.
 *
 * Raw weapon damage/vol/AP-loss rolls are always sorted first (see
 * weaponEffectsFirst) - a horizontal divider is inserted right after the last one,
 * splitting them visually from the item's real stats.
 */
function effectsGridHtml(effects, options) {
  options = options || {};
  effects = weaponEffectsFirst(effects || []);
  const lines = effects.map(effectLineHtml);
  if (options.specialSpellDescription) {
    lines.push(specialSpellLineHtml(options.specialSpellName, options.specialSpellDescription));
  }
  if (lines.length === 0) return "";

  let weaponLineCount = 0;
  for (const e of effects) {
    if (!isWeaponBlockEffect(e.label)) break;
    weaponLineCount++;
  }

  const half = Math.ceil(lines.length / 2);
  let col1 = lines.slice(0, half);
  let col2 = lines.slice(half);
  if (weaponLineCount > 0 && weaponLineCount < effects.length) {
    col1 = insertWeaponDivider(col1, 0, weaponLineCount);
    col2 = insertWeaponDivider(col2, half, weaponLineCount);
  }
  return `<div class="effects-grid"><div class="effects-col">${col1.join("")}</div>${col2.length ? `<div class="effects-col">${col2.join("")}</div>` : ""}</div>`;
}

// Askawawa 2.73's effects_templates text uses the singular "Dommage"/"Invocation"/"Pod"/"Soin"
// where this server's 2.51 data (and every hardcoded lookup below - STAT_ORDER, STAT_ICON_KEYS,
// combinedStats.get(...) calls for push/critical damage, etc.) expects the
// plural form. Canonicalizing here, at the one chokepoint every label lookup already goes
// through, fixes icons AND the stat aggregation (push/critical damage bonuses) in one place
// instead of duplicating this map at every call site.
const LABEL_CANONICALIZE = {
  "Dommage": "Dommages",
  "Dommage Air": "Dommages Air",
  "Dommage Eau": "Dommages Eau",
  "Dommage Feu": "Dommages Feu",
  "Dommage Neutre": "Dommages Neutre",
  "Dommage Terre": "Dommages Terre",
  "Dommage Critiques": "Dommages Critiques",
  "Dommage Pièges": "Dommages Pièges",
  "Dommage Poussée": "Dommages Poussée",
  "Invocation": "Invocations",
  "Pod": "Pods",
  "Soin": "Soins",
};

function stripSign(label) {
  const stripped = (label || "").replace(/^[+\-]\s*/, "").trim();
  return LABEL_CANONICALIZE[stripped] || stripped;
}

/** "PO" (Objet possédé) conditions reference another item by id - resolve that to its name instead of showing the raw id. */
function formatCondition(c) {
  if (c.code === "PO") {
    const refItem = ITEMS_BY_ID.get(parseInt(c.value, 10));
    const itemName = refItem ? refItem.name : `objet #${c.value}`;
    if (c.operator === "!") return `Ne pas être équipé de ${itemName}`;
    if (c.operator === "=") return `Être équipé de ${itemName}`;
  }
  return `${c.label} ${c.operator} ${c.value}`;
}

// Only these condition codes can actually be checked against the build (a plain
// stat-planning tool has no idea about guild/quest/alignment/account state etc.) -
// everything else is assumed met rather than flagged, to avoid false positives.
const CONDITION_STAT_LABELS = {
  "CA": "Agilité", "CC": "Chance", "CS": "Force", "CI": "Intelligence",
  "CW": "Sagesse", "CV": "Vitalité", "CM": "PM", "CP": "PA",
};

function conditionIsUnmet(c, combinedStats) {
  if (c.code === "PO") {
    const has = Object.values(equipped).some(it => it.id === parseInt(c.value, 10));
    if (c.operator === "=") return !has;
    if (c.operator === "!") return has;
    return false;
  }
  const statLabel = CONDITION_STAT_LABELS[c.code];
  if (statLabel) {
    const required = parseInt(c.value, 10);
    if (isNaN(required)) return false;
    const current = combinedStats.get(statLabel) || 0;
    if (c.operator === ">") return !(current > required);
    if (c.operator === "<") return !(current < required);
    if (c.operator === "=") return current !== required;
  }
  return false;
}

/** True if the item's own level exceeds the character's, or any checkable condition (stat requirement, PO object-owned) currently fails. */
function itemHasUnmetConditions(item) {
  if (!item) return false;
  if (item.level > getCharLevel()) return true;
  if (!item.conditions || item.conditions.length === 0) return false;
  const combined = computeCombinedStats(equipped, rollOverrides, forgemagie, getCharLevel(), characteristicPoints);
  return item.conditions.some(c => conditionIsUnmet(c, combined));
}

// ---------- Weapon damage simulation ----------
// Reproduces FightActor.CalculateDamageBonuses (server source) for a weapon strike:
//   dmg = max(0, (roll * (100 + STAT + Puissance + "Dommages d'armes") / 100
//               + ("Dommages" + "Dommages Critiques"[si crit] + "Dommages physiques/magiques" + "Dommages <élément>"))
//              * (100 + DamageMultiplicator) / 100)
//       * (1 + "% Dommages d'armes"/100) * (1 + "% Dommages mêlée ou distance"/100)
// No target is selected in a stat planner, so resistances (which only apply to a
// defender) are never subtracted - this matches what the in-game tooltip itself shows.
const DAMAGE_ELEMENT_CHARACTERISTIC = { "Terre": "Force", "Neutre": "Force", "Feu": "Intelligence", "Eau": "Chance", "Air": "Agilité" };
const DAMAGE_ELEMENT_PHYSMAGIC = { "Terre": "Dommages physiques", "Neutre": "Dommages physiques", "Feu": "Dommages magiques", "Eau": "Dommages magiques", "Air": "Dommages magiques" };

// Effect_DamageBestElement (server id 2822, "Dommages (Meilleur élément)" - used by
// Flamiche/Foudroiement/Marteau de Moon): server-side (DirectDamage.cs) picks whichever
// element's flat "Dommages X" bonus is highest on the caster - Neutral is the starting
// default, then Earth/Water/Air/Fire each only overtake it on a STRICT >, in that order.
// Not the same rule as HPSteal's best-element pick (that one compares actual computed
// damage instead of the raw stat) - this is the raw-stat variant specifically.
function findBestElement(combinedStats) {
  let best = "Neutre";
  let bestValue = combinedStats.get("Dommages Neutre") || 0;
  for (const el of ["Terre", "Eau", "Air", "Feu"]) {
    const v = combinedStats.get(`Dommages ${el}`) || 0;
    if (v > bestValue) { best = el; bestValue = v; }
  }
  return best;
}

/**
 * Generic version of the formula, shared by weapon strikes and spell casts - only the
 * "done damage %" branch differs (weapon vs spell) and whether melee/ranged applies.
 * A weapon's own criticalHitBonus is NOT handled here: it's a bonus to the BASE dice
 * roll (added to effect.min/max before this function ever sees them - see
 * computeWeaponDamageSimulation), not a flat amount tacked on after the formula.
 * element may be "Meilleur" (Effect_DamageBestElement) - resolved to a concrete element
 * from the current build's stats before any of the lookups below use it.
 */
function simulateDamageLine(effect, element, combinedStats, isCritical, opts) {
  if (element === "Meilleur") element = findBestElement(combinedStats);
  if (element === "MeilleurDegats") {
    // Same candidate order as the server (neutral, earth, air, fire, water), first strict max wins.
    let bestValue = -1;
    let best = "Neutre";
    for (const el of ["Neutre", "Terre", "Air", "Feu", "Eau"]) {
      const v = simulateDamageLine(effect, el, combinedStats, isCritical, opts).max;
      if (v > bestValue) { best = el; bestValue = v; }
    }
    element = best;
  }
  const stat = combinedStats.get(DAMAGE_ELEMENT_CHARACTERISTIC[element]) || 0;
  // "Maîtrise des armes" toggle (weapon damage panel only): +300 Puissance applied ONLY
  // to this simulation, never written into combinedStats - it must stay invisible in
  // "Statistiques totales" and everywhere else that reads the shared stats map.
  const puissance = (combinedStats.get("Puissance") || 0) + (opts.puissanceBonus || 0);
  const weaponFlatBonusPercent = opts.isWeaponAttack ? (combinedStats.get("Dommages d'armes") || 0) : 0; // rare, inside the % bracket
  const flatBonus = combinedStats.get("Dommages") || 0;
  const critFlatBonusStat = isCritical ? (combinedStats.get("Dommages Critiques") || 0) : 0;
  const physMagicBonus = combinedStats.get(DAMAGE_ELEMENT_PHYSMAGIC[element]) || 0;
  const eltBonus = combinedStats.get(`Dommages ${element}`) || 0;
  const mult = combinedStats.get("DamageMultiplicator") || 0; // not a real gear stat on this server, kept for completeness
  const doneDamagePercent = opts.isWeaponAttack
    ? (combinedStats.get("% Dommages d'armes") || 0)
    : (combinedStats.get("% Dommages aux sorts") || 0);
  const meleeOrRangedDonePercent = opts.isMelee
    ? (combinedStats.get("% Dommages mêlée") || 0)
    : (combinedStats.get("% Dommages distance") || 0);

  function apply(roll) {
    let amount = (roll * (100 + stat + puissance + weaponFlatBonusPercent) / 100
      + (flatBonus + critFlatBonusStat + physMagicBonus + eltBonus)) * (100 + mult) / 100;
    if (doneDamagePercent) amount *= (1 + doneDamagePercent / 100);
    if (meleeOrRangedDonePercent) amount *= (1 + meleeOrRangedDonePercent / 100);
    return Math.max(0, Math.floor(amount));
  }

  return { min: apply(effect.min), max: apply(effect.max) };
}

/**
 * "(PV rendus)" (Effect_HealHP_108) weapon/spell roll - server-side this goes through
 * FightActor.Heal(Damage) -> CalculateHeal(int), which is a completely different formula
 * from simulateDamageLine's damage formula (confirmed by reading FightActor.cs directly):
 *   floor(roll * (100 + Intelligence) / 100 + Soins)
 * No Puissance, no "Dommages"/element bonuses, no %-done-damage multipliers - only
 * Intelligence% and flat Soins (HealBonus) apply. The weapon's own criticalHitBonus is
 * also never added here (CharacterFighter.CalculateDamageBonuses, which is where that
 * bonus is applied, is only reached via the normal damage path - Heal() calls
 * CalculateHeal() directly and never touches CalculateDamageBonuses at all), so unlike
 * every other roll in this panel, a "PV rendus" line's critical value is the exact same
 * formula as its normal value, just with no separate weapon crit bonus added first.
 */
function simulateHealLine(effect, combinedStats, element, simOpts) {
  // Elemental heal ("(soins Feu)") scales with its element's characteristic (Eniripsa rule); everything else - and companions, whose
  // spells are not in the Eniripsa list server-side - scales with Intelligence.
  const elementStat = element && element !== "Neutre" && !(simOpts && simOpts.healIntelligence) ? DAMAGE_ELEMENT_CHARACTERISTIC[element] : null;
  const intelligence = combinedStats.get(elementStat || "Intelligence") || 0;
  const healBonus = combinedStats.get("Soins") || 0;
  function apply(roll) {
    return Math.max(0, Math.floor(roll * (100 + intelligence) / 100 + healBonus));
  }
  return { min: apply(effect.min), max: apply(effect.max) };
}

/**
 * Any "(dommages X)"/"(vol X)" roll line in an effect list (weapon or spell), paired
 * with its own critical-roll counterpart from criticalEffects - spells can have a
 * genuinely different, usually higher, roll for their own critical hit, not just the
 * same roll plus a stat bonus. Matched first by exact kind+element (most spells keep
 * the same element on crit), then - since some spells change ELEMENT entirely on a
 * critical hit (e.g. "Bluff": dommages Air normal -> dommages Eau critique) - by kind
 * alone against whatever critical effect is still unclaimed. critElement/critKind are
 * reported separately from element/kind so callers use the right stat (characteristic,
 * "Dommages X") and the right icon for the critical side. Weapons have no separate
 * critical effect list, so critEffect/critElement/critKind fall back to the normal
 * effect's own (their crit differentiation comes entirely from stats + the weapon's own
 * flat criticalHitBonus, applied by the caller before this function ever sees it).
 */
function damageRollLines(effects, criticalEffects) {
  const elements = ["Terre", "Feu", "Eau", "Air", "Neutre"];
  function parse(list) {
    const out = [];
    for (const e of list || []) {
      // "Dommages Poussée" is a flat, non-parenthesized stat effect (Category != 2), not
      // a "(dommages X)"-style roll - bypasses the bracketed-effect gate specifically.
      const isPoussee = stripSign(e.label) === "Dommages Poussée";
      if (!isWeaponEffect(e.label) && !isPoussee) continue;
      let element = elements.find(el => e.label.includes(el));
      let kind;
      if (isPoussee) kind = "poussee";
      else if (e.label.includes("vol")) kind = "vol";
      else if (e.label.includes("PV rendus") || e.label.includes("soins")) kind = "regen"; // heal: flat "PV rendus", or elemental "(soins Feu)" (element kept: it picks the characteristic)
      else kind = "dommages";
      // Effect_DamageBestElement (id 2822, plain "(dommages)" label, no fixed element) -
      // e.g. Flamiche/Foudroiement/Marteau de Moon - resolved to a concrete element from
      // the current build's stats at simulation time (see findBestElement). Same deal for
      // Effect_StealHPBestElement (2824, "vol de vie meilleur élément" - Félintion
      // Prismatique etc., added in a later session): server picks the element the exact
      // same way (DirectDamage.FindBestElementSchool), so it reuses findBestElement() too -
      // its "(vol meilleur élément)" label (see EffectLabelOverrides in Worker.cs) already
      // gets kind="vol" from the check below, this only needs to resolve its element.
      if (!element && (e.effectId === 2822 || e.effectId === 2824)) element = "Meilleur";
      // Effect_StealHPDamage (2828, "(vol Meilleur élément)" - Kyrja/Vajra): unlike the two above, the
      // server (HPSteal.FindBestSchool) picks the element whose COMPUTED damage is highest.
      if (!element && e.effectId === 2828) element = "MeilleurDegats";
      if (!element && kind !== "regen" && kind !== "poussee") continue; // e.g. "(Retrait PA)" - not a damage/regen/poussée roll
      out.push({ effect: e, element: element || null, kind });
    }
    return out;
  }
  const normalLines = parse(effects);
  const critPool = parse(criticalEffects);

  function takeCrit(kind, element) {
    let idx = critPool.findIndex(c => c.kind === kind && c.element === element);
    if (idx === -1) idx = critPool.findIndex(c => c.kind === kind);
    return idx === -1 ? null : critPool.splice(idx, 1)[0];
  }

  return normalLines.map(({ effect, element, kind }) => {
    const crit = takeCrit(kind, element);
    return {
      effect, element, kind,
      critEffect: crit ? crit.effect : effect,
      critElement: crit ? crit.element : element,
      critKind: crit ? crit.kind : kind,
    };
  });
}

/**
 * "Repousse de X case(s)" (effect id 5) carries no damage value of its own. The actual
 * server formula (FightFormulas.CalculatePushBackDamages, read from source - NOT the
 * naive "stat x distance" first assumed, which came out roughly 2x too high):
 *   floor((level/2 + (source.PushDamageBonus - target.PushDamageReduction) + 32) * range / (4 * 2^targets))
 * The planner has no selected enemy, so target's PushDamageReduction is treated as 0
 * (matches how every other damage line here already skips target resistances), and
 * targets=0 (2^0=1, no AoE-multi-target divisor) for a single-target preview. Synthesized
 * as an extra damage-panel line when a Repousse effect is present. The formula's
 * (level/2 + 32) part is NOT a gear bonus - it applies even with 0 Dommages Poussée - so
 * "Base" mode computes with pushDamageBonus forced to 0 (level/range still apply) rather
 * than showing a flat 0; "Réel" plugs in the build's actual stat. Not affected by the
 * spell's own critical roll (a push/collision isn't a crit-able hit).
 */
function pushDamageLine(effects, combinedStats, level) {
  const repousse = (effects || []).find(e => e.effectId === 5);
  if (!repousse) return null;
  // EffectDice.GetValues() takes a different branch when Value==0 && DiceFace==0 (its
  // own convention for "flat DiceNum, no range") - the distance ends up in Min/Max
  // (both equal, e.g. "Repousse de 3 case(s)" -> min:3,max:3), not in .value.
  const range = repousse.max || repousse.value || 0;
  const pushDamageBonus = combinedStats.get("Dommages Poussée") || 0;
  const lvl = Math.min(level || 0, 200);
  const compute = (bonus) => Math.max(0, Math.floor((lvl / 2 + bonus + 32) * range / 4));
  const baseAmount = compute(0);
  const realAmount = compute(pushDamageBonus);
  const fake = { effectId: 414, label: "Dommages Poussée", min: realAmount, max: realAmount };
  const baseVal = { min: baseAmount, max: baseAmount };
  const val = { min: realAmount, max: realAmount };
  // "poussee_calc", not "poussee": this is real inflicted damage (counts toward Total),
  // unlike a spell's own literal flat "Dommages Poussée" effect (a stat buff/grant, e.g.
  // "Trèfle" - not damage this spell itself deals, so kept out of the total).
  return {
    effect: fake, critEffect: fake, element: null, kind: "poussee_calc", critElement: null, critKind: "poussee_calc",
    base: baseVal, baseCritical: baseVal, normal: val, critical: val,
  };
}

function computeWeaponDamageSimulation(weapon, masteryEnabled) {
  const combined = computeCombinedStats(equipped, rollOverrides, forgemagie, getCharLevel(), characteristicPoints);
  const critRate = Math.min(100, Math.max(0, (weapon.criticalHitProbability || 0) + (combined.get("% Critique") || 0)));
  const isMelee = weapon.minRange <= 1 && weapon.weaponRange <= 1;
  // "Maîtrise des armes" is a weapon-damage-panel-only toggle: it never touches
  // combinedStats, so it stays invisible everywhere else (Statistiques totales, spells).
  const opts = { isMelee, isWeaponAttack: true, puissanceBonus: masteryEnabled ? 300 : 0 };
  const bonus = weapon.criticalHitBonus || 0;
  const lines = damageRollLines(weapon.effects, null).map(({ effect, element, kind, critElement, critKind }) => {
    // Weapons have no separate CriticalEffectsBin (that's a spell-only mechanic): their
    // own criticalHitBonus is a bonus to the BASE dice roll on a critical hit (both min
    // and max), which then goes through the exact same formula as the normal roll. Does
    // not apply to "PV rendus" (flat HP return isn't a weapon damage roll).
    const critEffect = (bonus && kind !== "regen") ? { ...effect, min: effect.min + bonus, max: effect.max + bonus } : effect;
    const base = { min: effect.min, max: effect.max };
    const baseCritical = { min: critEffect.min, max: critEffect.max };
    // "Dommages Poussée" is a flat effect, not a stat-scaled roll - show as-is. "PV rendus"
    // goes through the CalculateHeal formula (see simulateHealLine), not the damage formula.
    const flat = kind === "poussee";
    const normal = kind === "regen" ? simulateHealLine(effect, combined, element)
      : flat ? base : simulateDamageLine(effect, element, combined, false, opts);
    const critical = kind === "regen" ? simulateHealLine(critEffect, combined, critElement)
      : flat ? baseCritical : simulateDamageLine(critEffect, critElement, combined, true, opts);
    return { effect, critEffect, element, kind, critElement, critKind, base, baseCritical, normal, critical };
  });
  const pushLine = pushDamageLine(weapon.effects, combined, getCharLevel());
  if (pushLine) lines.push(pushLine);
  // Most weapons always have a real critical hit (stat-driven, even with no distinct roll
  // of their own) - but a handful (e.g. Dagues de Srambad) have criticalHitProbability=0
  // as a hard "this weapon can never crit" rule, not just a default that gear can raise -
  // treat those the same as a spell with no critical variant at all.
  const hasCritVariant = (weapon.criticalHitProbability || 0) > 0;
  return { critRate, hasCritVariant, lines };
}

/**
 * Same simulation for one spell grade - isMelee/isWeaponAttack differ, no weapon
 * criticalHitBonus, and the critical roll comes from the grade's own CriticalEffects
 * when present. Unlike weapons (which always crit via player stats even with no
 * distinct roll of their own), a spell whose raw CriticalEffectsBin is genuinely empty
 * cannot crit at all - e.g. a glyph/trap's own "lay it down" cast has no critical
 * version server-side (only the thing it triggers can, and that's already merged into
 * this same grade's Effects, not a separate crit roll). hasCritVariant flags this so
 * the panel can skip the critical column entirely instead of showing a misleading
 * "critical" value that's really just the normal roll plus the player's crit stats.
 */
function computeSpellGradeDamageSimulation(grade, simOpts) {
  const combined = computeCombinedStats(equipped, rollOverrides, forgemagie, getCharLevel(), characteristicPoints);
  const hasCritVariant = (grade.criticalEffects || []).length > 0;
  const critRate = Math.min(100, Math.max(0, (grade.criticalHitProbability || 0) + (combined.get("% Critique") || 0)));
  const isMelee = grade.minRange <= 1 && grade.range <= 1;
  const opts = { isMelee, isWeaponAttack: false };
  const lines = damageRollLines(grade.effects, grade.criticalEffects).map(({ effect, critEffect, element, kind, critElement, critKind }) => {
    const base = { min: effect.min, max: effect.max };
    const baseCritical = { min: critEffect.min, max: critEffect.max };
    // "Dommages Poussée" is a flat effect, not a stat-scaled roll - show as-is. "PV rendus"
    // goes through the CalculateHeal formula (see simulateHealLine), not the damage formula.
    const flat = kind === "poussee";
    const normal = kind === "regen" ? simulateHealLine(effect, combined, element, simOpts)
      : flat ? base : simulateDamageLine(effect, element, combined, false, opts);
    const critical = kind === "regen" ? simulateHealLine(critEffect, combined, critElement, simOpts)
      : flat ? baseCritical : simulateDamageLine(critEffect, critElement, combined, true, opts);
    return { effect, critEffect, element, kind, critElement, critKind, base, baseCritical, normal, critical };
  });
  const pushLine = pushDamageLine(grade.effects, combined, getCharLevel());
  if (pushLine) lines.push(pushLine);
  // Lines that never land together on one target ("alternative": WawaSync's SousSorts.cs): the same roll is written once, and no total.
  const seen = new Set();
  const kept = lines.filter(l => {
    if (!l.effect.alternative) return true;
    const id = [l.effect.label, l.base.min, l.base.max, l.critEffect.label, l.baseCritical.min, l.baseCritical.max].join("|");
    return !seen.has(id) && seen.add(id);
  });
  const noTotal = kept.filter(l => l.effect.alternative).length > 1;
  return { critRate, hasCritVariant, lines: kept, noTotal, subLines: subEffectLines(grade, combined, opts, simOpts, hasCritVariant) };
}

/**
 * The hits a card does not show by itself (grade.subEffects, written by WawaSync's SousSorts.cs): traps of an ultimate, growing poison,
 * bomb, turret, summon... each with a note that says when it happens. Same formulas as the card's own lines, except that:
 *  - a summon hits with its own characteristics (summon): its base grows by 1% per level of the character, and an Osamodas' creature
 *    (share) also takes a part of the character's own Power, damage and characteristic;
 *  - "mult" is a percentage of the final amount (bomb combo, hit reduced by half);
 *  - "triggered" hits come later, without the critical hit of the cast.
 * Never part of the card's total: they depend on the situation.
 */
const SUMMON_ELEMENTS = ["Terre", "Feu", "Eau", "Air"];
function summonStats(summon, combined, level) {
  const stats = new Map();
  const share = (summon.share || 0) / 100;
  SUMMON_ELEMENTS.forEach((el, i) => {
    const elementShare = summon.share ? (summon.elementShare[i] || 0) / 100 : 0;
    const own = Math.floor((summon.base[i] || 0) * (100 + level) / 100) + (summon.bonus[i] || 0);
    const characteristic = DAMAGE_ELEMENT_CHARACTERISTIC[el];
    stats.set(characteristic, own + Math.floor((combined.get(characteristic) || 0) * elementShare));
    stats.set(`Dommages ${el}`, Math.floor((combined.get(`Dommages ${el}`) || 0) * elementShare));
  });
  stats.set("Puissance", (summon.power || 0) + Math.floor((combined.get("Puissance") || 0) * share));
  stats.set("Dommages", Math.floor((combined.get("Dommages") || 0) * share));
  return stats;
}

function subEffectLines(grade, combined, opts, simOpts, cardCanCrit) {
  const level = getCharLevel();
  const out = [];
  for (const sub of grade.subEffects || []) {
    if ((sub.levelMin && level < sub.levelMin) || (sub.levelMax && level > sub.levelMax)) continue;
    const stats = sub.summon ? summonStats(sub.summon, combined, level) : combined;
    const own = sub.summon ? { isMelee: opts.isMelee, isWeaponAttack: false } : opts;
    const effect = { effectId: sub.effectId, label: sub.label, min: sub.min, max: sub.max };
    const parsed = damageRollLines([effect], null)[0];
    if (!parsed) continue;
    const { kind } = parsed;
    let { element } = parsed;
    if (sub.summon && element && element.startsWith("Meilleur")) {
      // its best element: the highest result, not the character's best bonus
      element = SUMMON_ELEMENTS.map(el => ({ el, v: simulateDamageLine(effect, el, stats, false, own).max })).reduce((a, b) => (b.v > a.v ? b : a)).el;
    }
    const scale = v => ({ min: Math.floor(v.min * (sub.mult || 100) / 100), max: Math.floor(v.max * (sub.mult || 100) / 100) });
    const compute = (e, crit) => scale(kind === "regen" ? simulateHealLine(e, stats, element, sub.summon ? null : simOpts) : simulateDamageLine(e, element, stats, crit, own));
    const canCrit = !sub.triggered && (sub.own || sub.critMax !== undefined || cardCanCrit);
    const critEffect = sub.critMax !== undefined ? { ...effect, min: sub.critMin, max: sub.critMax } : effect;
    out.push({
      note: sub.note, canCrit, effect, critEffect, element, kind, critElement: element, critKind: kind,
      base: scale(effect), baseCritical: scale(critEffect), normal: compute(effect, false), critical: compute(critEffect, true),
    });
  }
  return out;
}

function subEffectsHtml(sim, mode) {
  const lines = sim.subLines || [];
  if (lines.length === 0) return "";
  const groups = [];
  for (const l of lines) {
    const last = groups[groups.length - 1];
    if (last && last.note === l.note && last.canCrit === l.canCrit) last.lines.push(l);
    else groups.push({ note: l.note, canCrit: l.canCrit, lines: [l] });
  }
  const column = (g, key) => `<div class="damage-two-col-col">${g.lines.map(l => damageLineHtml(l, key)).join("")}</div>`;
  // The card has no damage of its own: the two columns get their titles here (critical lines are the gold ones).
  const titles = sim.lines.length === 0 && groups.some(g => g.canCrit)
    ? '<div class="damage-two-col"><div class="damage-two-col-col"><h4>Dégâts non critiques</h4></div><div class="damage-two-col-col"><h4>Dégâts critiques</h4></div></div>' : "";
  return `<div class="damage-sub">${titles}${groups.map(g => `<div class="damage-sub-group"><div class="damage-sub-note">${escapeHtml(g.note)}</div>
    <div class="damage-two-col">${column(g, mode === "base" ? "base" : "normal")}${g.canCrit ? column(g, mode === "base" ? "baseCritical" : "critical") : ""}</div></div>`).join("")}</div>`;
}

function damageLineHtml(line, key) {
  const isCrit = key.includes("ritical");
  const kind = isCrit ? line.critKind : line.kind;
  const srcEffect = isCrit ? line.critEffect : line.effect;
  const icon = effectLineIcon(srcEffect.label, srcEffect.effectId);
  const v = line[key];
  // Always render the label span (even empty) so it reserves a fixed column width -
  // the icon/value must line up whether or not this particular line says "Vol".
  const kindLabel = `<span class="damage-kind-label">${kind === "vol" ? "Vol" : (kind === "regen" && /soins/.test(srcEffect.label) ? "Soin" : "")}</span>`;
  let valueText = `${v.min} à ${v.max}`;
  let regainNote = "";
  if (kind === "regen" || kind === "poussee") {
    // "PV rendus"/"Dommages Poussée" are themselves the gain/bonus amount - show as a "+".
    valueText = `+${v.min} à +${v.max}`;
  } else if (kind === "vol") {
    // Vol de vie: the caster only actually regains half of the damage dealt on this line.
    const halfMin = Math.floor(v.min / 2);
    const halfMax = Math.floor(v.max / 2);
    regainNote = ` <span class="damage-regain-note">(${gameIcon("pv")} ${halfMin} à ${halfMax})</span>`;
  }
  return `<span class="damage-two-col-line${isCrit ? " critical" : ""}">${kindLabel}${icon ? `<span class="stat-icon">${icon}</span>` : ""}${valueText}${regainNote}</span>`;
}

/**
 * Renders a damage simulation as 2 plain columns - non-critique left, critique right -
 * one value line per damage roll, icon-only (no repeated "Dommages Terre :" text per
 * line): which line is which element is conveyed by the icon and by the two columns
 * lining up row-for-row. "réel" (default) shows values simulated from the current
 * build's stats; "base" shows the raw roll (spell criticals use their own distinct
 * CriticalEffects roll here too, when the spell has one - not the same value twice).
 */
function damageTwoColumnHtml(sim, mode) {
  if (sim.lines.length === 0) return '<div class="stat-empty">Pas de ligne de dégâts/vol de vie.</div>';
  const key1 = mode === "base" ? "base" : "normal";
  const col1 = sim.lines.map(l => damageLineHtml(l, key1)).join("");
  // No critical column at all when the spell genuinely cannot crit (see hasCritVariant) -
  // showing one would just repeat the normal roll plus the player's crit stats, implying
  // a critical hit is possible when it isn't.
  if (sim.hasCritVariant === false) {
    return `<div class="damage-two-col"><div class="damage-two-col-col"><h4>${mode === "base" ? "Dégâts de base" : "Dégâts"}</h4>${col1}</div></div>`;
  }
  const key2 = mode === "base" ? "baseCritical" : "critical";
  const col2 = sim.lines.map(l => damageLineHtml(l, key2)).join("");
  return `<div class="damage-two-col">
    <div class="damage-two-col-col"><h4>${mode === "base" ? "Dégâts de base" : "Dégâts non critiques"}</h4>${col1}</div>
    <div class="damage-two-col-col"><h4>${mode === "base" ? "Dégâts de base critiques" : "Dégâts critiques"}</h4>${col2}</div>
  </div>`;
}

/**
 * Sum of every line's min/max, per column - "PV rendus" lines are excluded (they're a
 * flat HP return to the caster, not damage inflicted, so they don't belong in a damage
 * total). A line's critical side can carry a different kind than its normal side is rare
 * in practice but checked independently (critKind) to stay correct either way.
 */
function damageTotalHtml(sim, mode) {
  if (sim.lines.length === 0) return "";
  if (sim.noTotal) return '<div class="damage-no-total">Ces lignes ne s\'appliquent pas toutes en même temps : pas de total.</div>';
  const key1 = mode === "base" ? "base" : "normal";
  let min1 = 0, max1 = 0;
  for (const l of sim.lines) {
    if (l.kind !== "regen" && l.kind !== "poussee") { min1 += l[key1].min; max1 += l[key1].max; }
  }
  if (sim.hasCritVariant === false) {
    return `<div class="damage-two-col damage-total-row"><div class="damage-two-col-col"><h4>Total</h4><span class="damage-two-col-line">${min1} à ${max1}</span></div></div>`;
  }
  const key2 = mode === "base" ? "baseCritical" : "critical";
  let min2 = 0, max2 = 0;
  for (const l of sim.lines) {
    if (l.critKind !== "regen" && l.critKind !== "poussee") { min2 += l[key2].min; max2 += l[key2].max; }
  }
  return `<div class="damage-two-col damage-total-row">
    <div class="damage-two-col-col"><h4>Total</h4><span class="damage-two-col-line">${min1} à ${max1}</span></div>
    <div class="damage-two-col-col"><h4>Total</h4><span class="damage-two-col-line critical">${min2} à ${max2}</span></div>
  </div>`;
}

/**
 * Damage section with a "Base"/"Réel" toggle pair on the right, same row as the
 * column headers. Both renderings are built upfront and toggled via a "hidden" class -
 * cheap since the underlying sim values are already computed, and avoids re-rendering
 * on click. Call wireDamageToggle(cardEl) once the returned HTML is in the DOM.
 */
function damageSectionHtml(sim) {
  const hasSub = (sim.subLines || []).length > 0;
  if (sim.lines.length === 0 && !hasSub) return "";
  const content = mode => (sim.lines.length > 0 ? damageTwoColumnHtml(sim, mode) + damageTotalHtml(sim, mode) : "") + subEffectsHtml(sim, mode);
  return `
    <div class="damage-toggle-row">
      <div class="damage-toggle-buttons">
        <button type="button" class="damage-toggle-btn active" data-mode="reel">Réel</button>
        <button type="button" class="damage-toggle-btn" data-mode="base">Base</button>
      </div>
    </div>
    <div class="damage-content" data-mode="reel">${content("reel")}</div>
    <div class="damage-content hidden" data-mode="base">${content("base")}</div>
  `;
}

function wireDamageToggle(cardEl) {
  const buttons = cardEl.querySelectorAll(".damage-toggle-btn");
  buttons.forEach(btn => {
    btn.addEventListener("click", () => {
      const mode = btn.dataset.mode;
      buttons.forEach(b => b.classList.toggle("active", b === btn));
      cardEl.querySelectorAll(".damage-content").forEach(c => c.classList.toggle("hidden", c.dataset.mode !== mode));
    });
  });
}

function escapeHtml(s) {
  return (s || "").replace(/[&<>"']/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));
}

/** Builds an <img> for the item's icon, falling back to an emoji glyph (or a placeholder image path) if the icon is missing or fails to load. */
function itemIconEl(item, fallbackGlyph, className) {
  if (!item || !item.iconId) {
    if (typeof fallbackGlyph === "string" && fallbackGlyph.startsWith("icons/")) {
      const img = document.createElement("img");
      img.className = className + " icon-placeholder";
      img.src = fallbackGlyph;
      img.alt = "";
      return img;
    }
    const span = document.createElement("span");
    span.className = className + " icon-fallback";
    span.textContent = fallbackGlyph;
    return span;
  }
  const img = document.createElement("img");
  img.className = className;
  img.src = `icons/${item.iconId}.png`;
  img.alt = "";
  img.addEventListener("error", () => {
    const span = document.createElement("span");
    span.className = className + " icon-fallback";
    span.textContent = fallbackGlyph;
    img.replaceWith(span);
  });
  return img;
}

/** Same fallback pattern as itemIconEl, but for a spell's own icon (separate id namespace/folder, extracted from the client's gfx/spells/all.swf via FFDec). */
function spellIconEl(spell, fallbackGlyph, className) {
  if (!spell || !spell.iconId) {
    const span = document.createElement("span");
    span.className = className + " icon-fallback";
    span.textContent = fallbackGlyph;
    return span;
  }
  const img = document.createElement("img");
  img.className = className;
  img.src = `icons/spells/${spell.iconId}.png`;
  img.alt = "";
  img.addEventListener("error", () => {
    const span = document.createElement("span");
    span.className = className + " icon-fallback";
    span.textContent = fallbackGlyph;
    img.replaceWith(span);
  });
  return img;
}

// ---------- Panoplie ----------

function equipEntireSet(setId) {
  const set = SETS_BY_ID.get(setId);
  if (!set) return;

  const usedThisPass = new Set();
  for (const itemId of set.itemIds) {
    const item = ITEMS_BY_ID.get(itemId);
    if (!item) continue;
    const candidates = UI_SLOTS.filter(s => s.dataSlot === dataSlotForItem(item)).map(s => s.id);
    if (candidates.length === 0) continue;

    let target = candidates.find(id => !equipped[id] && !usedThisPass.has(id));
    if (!target) target = candidates.find(id => !usedThisPass.has(id)) || candidates[0];
    usedThisPass.add(target);

    unequipSlot(target);
    equipped[target] = petAtLevel(item, petLevel);
  }

  saveEquipped();
  renderPaperdoll();
  renderStats();
  if (activeUiSlot) {
    if (!document.getElementById("detailContent").classList.contains("hidden")) {
      if (equipped[activeUiSlot]) renderDetail(activeUiSlot);
      else closeSidePanel();
    } else {
      renderItemList();
    }
  }
}

function openSetPreview(setId) {
  const set = SETS_BY_ID.get(setId);
  if (!set) return;
  currentSetPreviewId = setId;

  document.getElementById("setModalTitle").textContent = set.name + idSuffix(set.id);
  document.getElementById("setModalCompatBtn").onclick = () => openCompatibleSetsModal(setId);
  const body = document.getElementById("setModalBody");
  body.innerHTML = "";

  const itemsSection = document.createElement("div");
  itemsSection.className = "modal-section";
  itemsSection.innerHTML = `<h3>Objets (${set.itemIds.length} pièces)</h3>`;
  for (const itemId of set.itemIds) {
    const item = ITEMS_BY_ID.get(itemId);
    if (!item) continue;
    const row = document.createElement("div");
    row.className = "set-item-row";
    row.appendChild(itemIconEl(item, "🎒", "item-icon"));
    const name = document.createElement("span");
    name.className = "set-item-name";
    name.textContent = item.name + idSuffix(item.id);
    row.appendChild(name);
    const level = document.createElement("span");
    level.className = "set-item-level";
    level.textContent = `Nv. ${item.level}`;
    row.appendChild(level);
    const equipBtn = document.createElement("button");
    equipBtn.type = "button";
    equipBtn.className = "equip-item-btn";
    equipBtn.textContent = "Équiper";
    equipBtn.addEventListener("click", () => {
      equipSingleItem(item);
      openSetPreview(setId);
    });
    row.appendChild(equipBtn);

    if ((item.effects && item.effects.length) || item.specialSpellDescription) {
      const eff = document.createElement("div");
      eff.className = "set-item-effects";
      eff.innerHTML = effectsGridHtml(item.effects || [], { specialSpellName: item.specialSpellName, specialSpellDescription: item.specialSpellDescription });
      row.appendChild(eff);
    }

    itemsSection.appendChild(row);
  }
  body.appendChild(itemsSection);

  const bonusSection = document.createElement("div");
  bonusSection.className = "modal-section";
  bonusSection.innerHTML = "<h3>Bonus par nombre de pièces équipées</h3>";
  (set.bonuses || []).forEach((tierEffects, idx) => {
    const count = idx + 1;
    if (count < 2) return; // 1 piece never grants a set bonus
    if (count > maxWearableSetPieces(set) && !(tierEffects && tierEffects.length)) return; // unreachable (e.g. two belts)
    const tier = document.createElement("div");
    tier.className = "set-tier";
    const title = document.createElement("div");
    title.className = "set-tier-title";
    title.textContent = `${count} pièces`;
    tier.appendChild(title);

    if (tierEffects && tierEffects.length > 0) {
      const eff = document.createElement("div");
      eff.className = "item-effects";
      eff.innerHTML = effectsGridHtml(tierEffects);
      tier.appendChild(eff);
    } else {
      const none = document.createElement("div");
      none.className = "stat-empty";
      none.textContent = "Pas de bonus à ce nombre de pièces.";
      tier.appendChild(none);
    }
    bonusSection.appendChild(tier);
  });
  body.appendChild(bonusSection);

  const equipAllBtn = document.createElement("button");
  equipAllBtn.type = "button";
  equipAllBtn.className = "set-card-equip-all";
  equipAllBtn.textContent = "Équiper la panoplie entière";
  equipAllBtn.addEventListener("click", () => {
    equipEntireSet(setId);
    openSetPreview(setId);
  });
  body.appendChild(equipAllBtn);

  document.getElementById("setModalOverlay").classList.remove("hidden");
}

function closeSetPreview() {
  document.getElementById("setModalOverlay").classList.add("hidden");
  currentSetPreviewId = null;
}

// ---------- Sets browser ----------

// "Pano Multi": a set where at least one SINGLE item (not the set's stats pooled
// together) matches one of three "generalist" patterns - a pure-Puissance item (no
// characteristic at all), an item granting all 4 characteristics, or an item granting
// all 4 elemental damages. Checked per-item, unlike the other flags below (which are a
// union across the whole set) because the point is "does one piece do this by itself".
function itemMatchesMultiPattern(item) {
  const labels = new Set((item.effects || []).map(eff => stripSign(eff.label)));
  const hasAnyCharacteristic = labels.has("Force") || labels.has("Chance") || labels.has("Intelligence") || labels.has("Agilité");
  if (labels.has("Puissance") && !hasAnyCharacteristic) return true;
  if (labels.has("Force") && labels.has("Chance") && labels.has("Intelligence") && labels.has("Agilité")) return true;
  if (labels.has("Dommages Terre") && labels.has("Dommages Eau") && labels.has("Dommages Feu") && labels.has("Dommages Air")) return true;
  return false;
}

// Sets manually flagged as "Pano Multi" despite not matching any automatic criteria below -
// a human judgment call, not a data bug. Keyed by set id.
const MANUAL_MULTI_SET_IDS = new Set([
]);

const ELEMENTAL_DAMAGE_LABELS = ["Dommages Terre", "Dommages Eau", "Dommages Feu", "Dommages Air"];

function computeSetFlags(set) {
  // Only a genuine bonus counts towards "has this stat" - a malus line (operator "-", e.g.
  // "-100 Intelligence" on an otherwise offensive panoplie) must not make the set match a
  // "Pano Intelligence"/"Bonus pano PA" filter just because the label matches.
  const bonusLabels = new Set();
  for (const tier of set.bonuses || []) for (const eff of tier) if (eff.operator !== "-") bonusLabels.add(stripSign(eff.label));

  const itemLabels = new Set();
  let multi = MANUAL_MULTI_SET_IDS.has(set.id);
  for (const itemId of set.itemIds) {
    const item = ITEMS_BY_ID.get(itemId);
    if (!item) continue;
    for (const eff of item.effects || []) if (eff.operator !== "-") itemLabels.add(stripSign(eff.label));
    if (itemMatchesMultiPattern(item)) multi = true;
  }
  // Pooled across the whole set (unlike itemMatchesMultiPattern, which checks a single item):
  // all 4 elemental damages present somewhere in the set, even if spread one-per-item (e.g.
  // Panoplie de Boréale - each piece grants a different single element, but all 4 show up
  // once the set is fully equipped).
  if (ELEMENTAL_DAMAGE_LABELS.every(label => itemLabels.has(label))) multi = true;

  const force = itemLabels.has("Force");
  const intelligence = itemLabels.has("Intelligence");
  const chance = itemLabels.has("Chance");
  const agilite = itemLabels.has("Agilité");

  return {
    pa: bonusLabels.has("PA"),
    pm: bonusLabels.has("PM"),
    force,
    intelligence,
    chance,
    agilite,
    dopou: itemLabels.has("Dommages Poussée"),
    docri: itemLabels.has("Dommages Critiques"),
    multi,
  };
}

function computeSetMaxLevel(set) {
  let max = 0;
  for (const itemId of set.itemIds) {
    const item = ITEMS_BY_ID.get(itemId);
    if (item && item.level > max) max = item.level;
  }
  return max;
}

function getEffectComparableValue(effect) {
  const sign = effect.operator === "-" ? -1 : 1;
  let raw;
  if (effect.value !== undefined) raw = effect.value;
  else if (effect.max !== undefined) raw = effect.max;
  else if (effect.min !== undefined) raw = effect.min;
  else raw = 0;
  return sign * raw;
}

/** Builds one toggle-chip-group (chip + its "minimum value" box) for a single stat, shared
 * by the normal filter row and the weapon-only "PV rendus" chip prepended to it below. */
function createStatFilterChipGroup(stat) {
  const existing = activeStatFilters.find(f => f.stat === stat);

  const group = document.createElement("div");
  group.className = "stat-toggle-chip-group" + (existing ? " active" : "");

  const chip = document.createElement("button");
  chip.type = "button";
  chip.className = "filter-chip" + (existing ? " active" : "");
  chip.innerHTML = `${statIcon(stat)} ${escapeHtml(stat)}`;
  group.appendChild(chip);

  const valueBox = document.createElement("div");
  valueBox.className = "stat-toggle-chip-value-box";
  const valueInput = document.createElement("input");
  valueInput.type = "number";
  valueInput.className = "stat-toggle-chip-value";
  valueInput.min = "0";
  valueInput.placeholder = "Valeur mini";
  valueInput.value = existing ? existing.minValue : 0;
  valueInput.addEventListener("input", () => {
    const f = activeStatFilters.find(f => f.stat === stat);
    if (!f) return;
    const v = parseInt(valueInput.value, 10);
    f.minValue = isNaN(v) ? 0 : v;
    renderItemList();
  });
  valueBox.appendChild(valueInput);
  group.appendChild(valueBox);

  chip.addEventListener("click", () => {
    const idx = activeStatFilters.findIndex(f => f.stat === stat);
    if (idx >= 0) {
      activeStatFilters.splice(idx, 1);
      group.classList.remove("active");
      chip.classList.remove("active");
    } else {
      activeStatFilters.push({ stat, minValue: 0 });
      valueInput.value = 0;
      group.classList.add("active");
      chip.classList.add("active");
      valueInput.focus();
    }
    renderItemList();
  });

  return group;
}

/** Stat filters render as toggle chips (like the other boolean filter rows); activating one
    reveals a small value box directly beneath it to set the minimum threshold. Weapon-only
    raw-roll stats ("(dommages X)"/"(vol X)"/"(PV rendus)", isWeaponEffect) are excluded from
    this generic list - "PV rendus" gets its own chip prepended below, shown only while
    browsing the "Arme" slot since it's meaningless anywhere else. */
function renderStatFilterChips() {
  const row = document.getElementById("statFilterChipRow");
  const options = sortStatEntries(EFFECT_LABELS.filter(l => !isWeaponEffect(l)).map(l => [l])).map(([l]) => l);
  row.innerHTML = "";

  if (activeCategory === "arme" && EFFECT_LABELS.includes("(PV rendus)")) {
    row.appendChild(createStatFilterChipGroup("(PV rendus)"));
  } else {
    // Leaving the Arme panel: drop a lingering "(PV rendus)" filter rather than leave it
    // silently active (and unreachable) against a category it can never match on.
    const idx = activeStatFilters.findIndex(f => f.stat === "(PV rendus)");
    if (idx >= 0) activeStatFilters.splice(idx, 1);
  }

  for (const stat of options) {
    row.appendChild(createStatFilterChipGroup(stat));
  }
}

/** An item matches only if EVERY active characteristic filter is satisfied by one of its own effects. */
function itemMatchesStatFilters(item) {
  if (activeStatFilters.length === 0) return true;
  return activeStatFilters.every(({ stat, minValue }) =>
    (item.effects || []).some(eff => stripSign(eff.label) === stat && getEffectComparableValue(eff) >= minValue)
  );
}

function renderSetsFilterChips() {
  const row = document.getElementById("setsFilterRow");
  row.innerHTML = "";
  for (const def of SET_FILTER_DEFS) {
    const chip = document.createElement("button");
    chip.type = "button";
    chip.className = "filter-chip";
    chip.textContent = def.label;
    chip.addEventListener("click", () => {
      if (activeSetFilters.has(def.key)) activeSetFilters.delete(def.key);
      else activeSetFilters.add(def.key);
      chip.classList.toggle("active", activeSetFilters.has(def.key));
      renderSetsList();
    });
    row.appendChild(chip);
  }
}

function renderSetsSlotTypeFilterChips() {
  const row = document.getElementById("setsSlotFilterRow");
  if (!row) return;
  row.innerHTML = "";
  for (const def of SLOT_TYPE_FILTER_DEFS) {
    const chip = document.createElement("button");
    chip.type = "button";
    chip.className = "filter-chip";
    chip.textContent = def.label;
    chip.addEventListener("click", () => {
      if (activeSlotTypeFilters.has(def.key)) activeSlotTypeFilters.delete(def.key);
      else activeSlotTypeFilters.add(def.key);
      chip.classList.toggle("active", activeSlotTypeFilters.has(def.key));
      renderSetsList();
    });
    row.appendChild(chip);
  }
}

function renderSetsSlotTypeExcludeFilterChips() {
  const row = document.getElementById("setsSlotExcludeFilterRow");
  if (!row) return;
  row.innerHTML = "";
  for (const def of SLOT_TYPE_FILTER_DEFS) {
    const chip = document.createElement("button");
    chip.type = "button";
    chip.className = "filter-chip";
    chip.textContent = def.label;
    chip.addEventListener("click", () => {
      if (activeSlotTypeExcludeFilters.has(def.key)) activeSlotTypeExcludeFilters.delete(def.key);
      else activeSlotTypeExcludeFilters.add(def.key);
      chip.classList.toggle("active", activeSlotTypeExcludeFilters.has(def.key));
      renderSetsList();
    });
    row.appendChild(chip);
  }
}

/** A set matches only if it contains at least one item for EVERY active slot-type filter. */
function setMatchesSlotTypeFilters(set) {
  if (activeSlotTypeFilters.size === 0) return true;
  return [...activeSlotTypeFilters].every(slot =>
    set.itemIds.some(id => {
      const item = ITEMS_BY_ID.get(id);
      return item && item.slot === slot;
    })
  );
}

/** A set matches only if it contains NO item of ANY active exclude-slot-type filter. */
function setMatchesSlotTypeExcludeFilters(set) {
  if (activeSlotTypeExcludeFilters.size === 0) return true;
  return [...activeSlotTypeExcludeFilters].every(slot =>
    !set.itemIds.some(id => {
      const item = ITEMS_BY_ID.get(id);
      return item && item.slot === slot;
    })
  );
}

// ---------- Compatible panoplies (wearable together) ----------

function computeSetSlotTypes(set) {
  const types = new Set();
  for (const id of set.itemIds) {
    const item = ITEMS_BY_ID.get(id);
    if (item) types.add(item.slot);
  }
  return types;
}

/**
 * Two panoplies are "compatible" if their equipment slots don't clash - you can't
 * wear two coiffes at once, but the 2 anneau slots mean a ring type on both sides
 * never counts as a conflict. "full" = zero conflicting slot types; "partial" = at
 * least one conflict but still 2+ slot types that aren't shared between the two.
 */
function classifySetCompatibility(setA, setB) {
  const typesA = computeSetSlotTypes(setA);
  const typesB = computeSetSlotTypes(setB);
  const conflicting = [...typesA].filter(t => t !== "anneau" && typesB.has(t));
  const nonCommon = new Set([...typesA, ...typesB].filter(t => !(typesA.has(t) && typesB.has(t))));
  if (conflicting.length === 0) return "full";
  if (nonCommon.size >= 2) return "partial";
  return "none";
}

function openCompatibleSetsModal(setId) {
  const refSet = SETS_BY_ID.get(setId);
  if (!refSet) return;
  document.getElementById("compatibleSetsTitle").textContent = `Panoplies compatibles avec ${refSet.name}`;

  const candidates = [...SETS_BY_ID.values()].filter(s => s.id !== setId && s.itemIds.length > 0);
  const partial = [], full = [];
  for (const s of candidates) {
    const cls = classifySetCompatibility(refSet, s);
    if (cls === "partial") partial.push(s);
    else if (cls === "full") full.push(s);
  }

  const partialCol = document.getElementById("compatiblePartialColumn");
  partialCol.innerHTML = "";
  partialCol.appendChild(buildSetFilterPanel(`Partiellement compatibles (${partial.length})`, partial));

  const fullCol = document.getElementById("compatibleFullColumn");
  fullCol.innerHTML = "";
  fullCol.appendChild(buildSetFilterPanel(`Totalement compatibles (${full.length})`, full));

  document.getElementById("compatibleSetsModalOverlay").classList.remove("hidden");
}

function closeCompatibleSetsModal() {
  document.getElementById("compatibleSetsModalOverlay").classList.add("hidden");
}

/** Builds a self-contained mini panoplie browser (search/sort/level range/filter chips
 * + results) over a fixed candidate list, with its own local filter state - used to
 * give each column of the compatible-panoplies modal the same filters as the main
 * panoplie search, independently of each other. */
function buildSetFilterPanel(title, candidateSets) {
  const root = document.createElement("div");
  root.className = "compatible-panel";

  const heading = document.createElement("h3");
  heading.textContent = title;
  root.appendChild(heading);

  const controls = document.createElement("div");
  controls.className = "browser-controls";
  const searchInput = document.createElement("input");
  searchInput.type = "search";
  searchInput.placeholder = "Rechercher une panoplie...";
  const sortSelect = document.createElement("select");
  sortSelect.innerHTML = `
    <option value="level-asc">Niveau croissant</option>
    <option value="level-desc" selected>Niveau décroissant</option>
    <option value="name-asc">Nom (A-Z)</option>`;
  controls.appendChild(searchInput);
  controls.appendChild(sortSelect);
  root.appendChild(controls);

  const levelRow = document.createElement("div");
  levelRow.className = "level-range-row";
  const levelMinInput = document.createElement("input");
  levelMinInput.type = "number";
  levelMinInput.placeholder = "Min";
  const levelMaxInput = document.createElement("input");
  levelMaxInput.type = "number";
  levelMaxInput.placeholder = "Max";
  levelMaxInput.value = getCharLevel();
  const minLabel = document.createElement("label");
  minLabel.textContent = "Niv. min ";
  minLabel.appendChild(levelMinInput);
  const maxLabel = document.createElement("label");
  maxLabel.textContent = "Niv. max ";
  maxLabel.appendChild(levelMaxInput);
  levelRow.appendChild(minLabel);
  levelRow.appendChild(maxLabel);
  root.appendChild(levelRow);

  const activeBonusFilters = new Set();
  const bonusFilterRow = document.createElement("div");
  bonusFilterRow.className = "sets-filter-row";
  for (const def of SET_FILTER_DEFS) {
    const chip = document.createElement("button");
    chip.type = "button";
    chip.className = "filter-chip";
    chip.textContent = def.label;
    chip.addEventListener("click", () => {
      if (activeBonusFilters.has(def.key)) activeBonusFilters.delete(def.key);
      else activeBonusFilters.add(def.key);
      chip.classList.toggle("active", activeBonusFilters.has(def.key));
      rerender();
    });
    bonusFilterRow.appendChild(chip);
  }
  root.appendChild(bonusFilterRow);

  const slotLabel = document.createElement("div");
  slotLabel.className = "sets-filter-label";
  slotLabel.textContent = "Contient au moins un(e) :";
  root.appendChild(slotLabel);

  const activeSlotFilters = new Set();
  const slotFilterRow = document.createElement("div");
  slotFilterRow.className = "sets-filter-row";
  for (const def of SLOT_TYPE_FILTER_DEFS) {
    const chip = document.createElement("button");
    chip.type = "button";
    chip.className = "filter-chip";
    chip.textContent = def.label;
    chip.addEventListener("click", () => {
      if (activeSlotFilters.has(def.key)) activeSlotFilters.delete(def.key);
      else activeSlotFilters.add(def.key);
      chip.classList.toggle("active", activeSlotFilters.has(def.key));
      rerender();
    });
    slotFilterRow.appendChild(chip);
  }
  root.appendChild(slotFilterRow);

  const excludeLabel = document.createElement("div");
  excludeLabel.className = "sets-filter-label";
  excludeLabel.textContent = "Ne contient pas de/d' :";
  root.appendChild(excludeLabel);

  const activeSlotExcludeFilters = new Set();
  const slotExcludeFilterRow = document.createElement("div");
  slotExcludeFilterRow.className = "sets-filter-row";
  for (const def of SLOT_TYPE_FILTER_DEFS) {
    const chip = document.createElement("button");
    chip.type = "button";
    chip.className = "filter-chip";
    chip.textContent = def.label;
    chip.addEventListener("click", () => {
      if (activeSlotExcludeFilters.has(def.key)) activeSlotExcludeFilters.delete(def.key);
      else activeSlotExcludeFilters.add(def.key);
      chip.classList.toggle("active", activeSlotExcludeFilters.has(def.key));
      rerender();
    });
    slotExcludeFilterRow.appendChild(chip);
  }
  root.appendChild(slotExcludeFilterRow);

  const listEl = document.createElement("div");
  listEl.className = "item-list";
  root.appendChild(listEl);

  function rerender() {
    const search = searchInput.value.trim().toLowerCase();
    const sort = sortSelect.value;
    const levelMin = parseInt(levelMinInput.value, 10);
    const levelMax = parseInt(levelMaxInput.value, 10);

    let sets = candidateSets.slice();
    if (search) sets = sets.filter(s => s.name.toLowerCase().includes(search));
    if (!isNaN(levelMin)) sets = sets.filter(s => SET_MAX_LEVEL.get(s.id) >= levelMin);
    if (!isNaN(levelMax)) sets = sets.filter(s => SET_MAX_LEVEL.get(s.id) <= levelMax);
    if (activeBonusFilters.size > 0) {
      sets = sets.filter(s => {
        const flags = SET_FLAGS.get(s.id);
        return flags && [...activeBonusFilters].every(key => flags[key]);
      });
    }
    if (activeSlotFilters.size > 0) {
      sets = sets.filter(s => [...activeSlotFilters].every(slot =>
        s.itemIds.some(id => {
          const item = ITEMS_BY_ID.get(id);
          return item && item.slot === slot;
        })
      ));
    }
    if (activeSlotExcludeFilters.size > 0) {
      sets = sets.filter(s => [...activeSlotExcludeFilters].every(slot =>
        !s.itemIds.some(id => {
          const item = ITEMS_BY_ID.get(id);
          return item && item.slot === slot;
        })
      ));
    }
    if (sort === "level-asc") sets.sort((a, b) => SET_MAX_LEVEL.get(a.id) - SET_MAX_LEVEL.get(b.id) || byName(a, b));
    else if (sort === "level-desc") sets.sort((a, b) => SET_MAX_LEVEL.get(b.id) - SET_MAX_LEVEL.get(a.id) || byName(a, b));
    else sets.sort((a, b) => a.name.localeCompare(b.name));

    listEl.innerHTML = "";
    if (sets.length === 0) {
      listEl.innerHTML = '<div class="stat-empty">Aucune panoplie trouvée.</div>';
      return;
    }
    const frag = document.createDocumentFragment();
    for (const set of sets) frag.appendChild(renderSetCard(set));
    listEl.appendChild(frag);
  }

  searchInput.addEventListener("input", rerender);
  sortSelect.addEventListener("change", rerender);
  levelMinInput.addEventListener("input", rerender);
  levelMaxInput.addEventListener("input", rerender);

  rerender();
  return root;
}

function openSetsBrowser() {
  activeUiSlot = null;
  showSidePanel("sets");
  document.getElementById("setsSearchInput").value = "";
  document.getElementById("setsLevelMinInput").value = "";
  document.getElementById("setsLevelMaxInput").value = getCharLevel();
  document.getElementById("setsSortSelect").value = "level-desc";
  renderPaperdoll();
  renderSetsList();
}

function renderSetsList() {
  updateHiddenButtonsLabel();
  const listEl = document.getElementById("setsList");
  const search = document.getElementById("setsSearchInput").value.trim().toLowerCase();
  const sort = document.getElementById("setsSortSelect").value;

  const levelMin = parseInt(document.getElementById("setsLevelMinInput").value, 10);
  const levelMax = parseInt(document.getElementById("setsLevelMaxInput").value, 10);

  let sets = [...SETS_BY_ID.values()].filter(s => s.itemIds.length > 0 && !hiddenSetIds.has(s.id));
  if (search) sets = sets.filter(s => s.name.toLowerCase().includes(search));
  if (!isNaN(levelMin)) sets = sets.filter(s => SET_MAX_LEVEL.get(s.id) >= levelMin);
  if (!isNaN(levelMax)) sets = sets.filter(s => SET_MAX_LEVEL.get(s.id) <= levelMax);
  if (activeSetFilters.size > 0) {
    sets = sets.filter(s => {
      const flags = SET_FLAGS.get(s.id);
      return flags && [...activeSetFilters].every(key => flags[key]);
    });
  }
  sets = sets.filter(setMatchesSlotTypeFilters);
  sets = sets.filter(setMatchesSlotTypeExcludeFilters);
  if (sort === "level-asc") sets.sort((a, b) => SET_MAX_LEVEL.get(a.id) - SET_MAX_LEVEL.get(b.id) || byName(a, b));
  else if (sort === "level-desc") sets.sort((a, b) => SET_MAX_LEVEL.get(b.id) - SET_MAX_LEVEL.get(a.id) || byName(a, b));
  else sets.sort((a, b) => a.name.localeCompare(b.name));

  listEl.innerHTML = "";
  if (sets.length === 0) {
    listEl.innerHTML = '<div class="stat-empty">Aucune panoplie trouvée.</div>';
    return;
  }

  const frag = document.createDocumentFragment();
  for (const set of sets) frag.appendChild(renderSetCard(set));
  listEl.appendChild(frag);
}

function renderSetCard(set) {
  const card = document.createElement("div");
  card.className = "set-card";

  const summary = document.createElement("div");
  summary.className = "set-card-summary";

  const header = document.createElement("div");
  header.className = "set-card-header";

  const titleGroup = document.createElement("div");
  titleGroup.className = "set-card-title-group";
  titleGroup.innerHTML = `<span class="set-card-title"></span><span class="set-card-count">Nv. ${SET_MAX_LEVEL.get(set.id)} · ${set.itemIds.length} pièces</span>`;
  titleGroup.querySelector(".set-card-title").textContent = set.name + idSuffix(set.id);
  header.appendChild(titleGroup);

  const headerActions = document.createElement("div");
  headerActions.className = "set-card-header-actions";

  const quickEquipBtn = document.createElement("button");
  quickEquipBtn.type = "button";
  quickEquipBtn.className = "set-card-compat-btn";
  quickEquipBtn.textContent = "Équiper la panoplie entière";
  quickEquipBtn.addEventListener("click", (ev) => {
    ev.stopPropagation();
    equipEntireSet(set.id);
  });
  headerActions.appendChild(quickEquipBtn);

  const compatBtn = document.createElement("button");
  compatBtn.type = "button";
  compatBtn.className = "set-card-compat-btn";
  compatBtn.textContent = "Panoplies compatibles";
  compatBtn.addEventListener("click", (ev) => {
    ev.stopPropagation();
    openCompatibleSetsModal(set.id);
  });
  headerActions.appendChild(compatBtn);

  const hideCol = document.createElement("div");
  hideCol.className = "set-card-hide-col";

  const hideSetBtn = document.createElement("button");
  hideSetBtn.type = "button";
  hideSetBtn.className = "hide-btn";
  hideSetBtn.title = "Cacher cette panoplie";
  hideSetBtn.textContent = "Cacher";
  hideSetBtn.addEventListener("click", (ev) => {
    ev.stopPropagation();
    hiddenSetIds.add(set.id);
    saveHidden();
    renderSetsList();
  });
  hideCol.appendChild(hideSetBtn);

  const atelierSetBtn = document.createElement("button");
  atelierSetBtn.type = "button";
  atelierSetBtn.className = "atelier-send-btn";
  atelierSetBtn.title = "Envoyer toute la panoplie en atelier";
  const atelierSetImg = document.createElement("img");
  atelierSetImg.src = "icons/ui/atelier.png";
  atelierSetImg.alt = "";
  atelierSetBtn.appendChild(atelierSetImg);
  atelierSetBtn.addEventListener("click", (ev) => {
    ev.stopPropagation();
    sendSetToAtelier(set);
  });
  hideCol.appendChild(atelierSetBtn);

  headerActions.appendChild(hideCol);

  header.appendChild(headerActions);

  summary.appendChild(header);

  const iconsRow = document.createElement("div");
  iconsRow.className = "set-card-icons";
  for (const itemId of set.itemIds) {
    const item = ITEMS_BY_ID.get(itemId);
    if (!item) continue;
    const icon = itemIconEl(item, "🎒", "item-icon");
    icon.title = item.name;
    iconsRow.appendChild(icon);
  }
  summary.appendChild(iconsRow);

  summary.addEventListener("click", () => card.classList.toggle("expanded"));
  card.appendChild(summary);

  const details = document.createElement("div");
  details.className = "set-card-details";

  for (const itemId of set.itemIds) {
    const item = ITEMS_BY_ID.get(itemId);
    if (!item) continue;

    const row = document.createElement("div");
    row.className = "set-item-row";
    row.appendChild(itemIconEl(item, "🎒", "item-icon"));

    const name = document.createElement("span");
    name.className = "set-item-name";
    name.textContent = item.name + idSuffix(item.id);
    row.appendChild(name);

    const level = document.createElement("span");
    level.className = "set-item-level";
    level.textContent = `Nv. ${item.level}`;
    row.appendChild(level);

    const equipBtn = document.createElement("button");
    equipBtn.type = "button";
    equipBtn.className = "equip-item-btn";
    equipBtn.textContent = "Équiper";
    equipBtn.addEventListener("click", () => equipSingleItem(item));
    row.appendChild(equipBtn);

    if ((item.effects && item.effects.length) || item.specialSpellDescription) {
      const eff = document.createElement("div");
      eff.className = "set-item-effects";
      eff.innerHTML = effectsGridHtml(item.effects || [], { specialSpellName: item.specialSpellName, specialSpellDescription: item.specialSpellDescription });
      row.appendChild(eff);
    }

    details.appendChild(row);
  }

  (set.bonuses || []).forEach((tierEffects, idx) => {
    const count = idx + 1;
    if (count < 2) return; // 1 piece never grants a set bonus
    if (count > maxWearableSetPieces(set) && !(tierEffects && tierEffects.length)) return; // unreachable (e.g. two belts)

    const tier = document.createElement("div");
    tier.className = "set-tier";
    const title = document.createElement("div");
    title.className = "set-tier-title";
    title.textContent = `${count} pièces`;
    tier.appendChild(title);

    if (tierEffects && tierEffects.length > 0) {
      const eff = document.createElement("div");
      eff.className = "item-effects";
      eff.innerHTML = effectsGridHtml(tierEffects);
      tier.appendChild(eff);
    } else {
      const none = document.createElement("div");
      none.className = "stat-empty";
      none.textContent = "Pas de bonus à ce nombre de pièces.";
      tier.appendChild(none);
    }
    details.appendChild(tier);
  });

  const equipAllBtn = document.createElement("button");
  equipAllBtn.type = "button";
  equipAllBtn.className = "set-card-equip-all";
  equipAllBtn.textContent = "Équiper la panoplie entière";
  equipAllBtn.addEventListener("click", () => equipEntireSet(set.id));
  details.appendChild(equipAllBtn);

  card.appendChild(details);
  return card;
}

function equipSingleItem(item) {
  const candidates = UI_SLOTS.filter(s => s.dataSlot === dataSlotForItem(item)).map(s => s.id);
  if (candidates.length === 0) return;

  const target = candidates.find(id => !equipped[id]) || candidates[0];
  unequipSlot(target);
  equipped[target] = petAtLevel(item, petLevel);

  saveEquipped();
  renderPaperdoll();
  renderStats();
}

// ---------- Personnage / Parchotage ----------

function computeBaseStats(level) {
  return {
    "PA": level < 100 ? 6 : 7,
    "PM": 3,
    "Vitalité": 55 + 5 * level,
  };
}

function renderBaseStats() {
  const base = computeBaseStats(getCharLevel());
  const el = document.getElementById("baseStatsContent");
  el.innerHTML = `
    <div class="stat-row"><span>PA de base</span><span>${base["PA"]}</span></div>
    <div class="stat-row"><span>PM de base</span><span>${base["PM"]}</span></div>
    <div class="stat-row"><span>Vitalité de base (PV)</span><span>${base["Vitalité"]}</span></div>
  `;
}

// ---------- Points de caractéristiques à répartir (level-based budget) ----------

function characteristicPointsBudget(level) {
  return Math.max(0, 5 * level - 5);
}

// In-game exchange rate: the number typed for each stat IS the stat value you'll
// get. What it costs out of the shared pool is what scales - Vitalité costs 1
// pool point per point, Sagesse costs 3, and the 4 elemental stats (Force/
// Intelligence/Chance/Agilité) get progressively more expensive per point as the
// stat value climbs past each 100-point tier (0-100: x1, 100-200: x2, 200-300:
// x3, 300+: x4) - e.g. 200 Agilité costs 100*1 + 100*2 = 300 pool points.
const CHARACTERISTIC_FLAT_RATES = { "Vitalité": 1, "Sagesse": 3 };
const ELEMENTAL_CHARACTERISTIC_STATS = new Set(["Force", "Intelligence", "Chance", "Agilité"]);
const ELEMENTAL_STAT_TIERS = [
  { span: 100, rate: 1 },
  { span: 100, rate: 2 },
  { span: 100, rate: 3 },
];
const ELEMENTAL_STAT_TIER_RATE_BEYOND = 4;

function statValueToPoolCost(stat, statValue) {
  const v = statValue || 0;
  if (v <= 0) return 0;
  if (CHARACTERISTIC_FLAT_RATES[stat]) return v * CHARACTERISTIC_FLAT_RATES[stat];
  if (!ELEMENTAL_CHARACTERISTIC_STATS.has(stat)) return v;

  let remaining = v;
  let cost = 0;
  for (const tier of ELEMENTAL_STAT_TIERS) {
    if (remaining <= 0) break;
    const used = Math.min(remaining, tier.span);
    cost += used * tier.rate;
    remaining -= used;
  }
  if (remaining > 0) cost += remaining * ELEMENTAL_STAT_TIER_RATE_BEYOND;
  return cost;
}

// Inverse of statValueToPoolCost: the highest stat value affordable with a given
// pool budget, used to clamp input as the user types past what's left.
function maxStatValueForPoolBudget(stat, budget) {
  const b = Math.max(0, budget || 0);
  if (CHARACTERISTIC_FLAT_RATES[stat]) return Math.floor(b / CHARACTERISTIC_FLAT_RATES[stat]);
  if (!ELEMENTAL_CHARACTERISTIC_STATS.has(stat)) return b;

  let remainingBudget = b;
  let value = 0;
  for (const tier of ELEMENTAL_STAT_TIERS) {
    const tierFullCost = tier.span * tier.rate;
    if (remainingBudget >= tierFullCost) {
      value += tier.span;
      remainingBudget -= tierFullCost;
    } else {
      value += remainingBudget / tier.rate;
      remainingBudget = 0;
      break;
    }
  }
  if (remainingBudget > 0) value += remainingBudget / ELEMENTAL_STAT_TIER_RATE_BEYOND;
  return Math.floor(value);
}

function updateCharacteristicPointsBudget() {
  const el = document.getElementById("pointsBudgetValue");
  if (!el) return;
  const budget = characteristicPointsBudget(getCharLevel());
  const spent = PARCHOTAGE_STATS.reduce((sum, s) => sum + statValueToPoolCost(s, characteristicPoints[s]), 0);
  const remaining = budget - spent;
  el.textContent = `${remaining} / ${budget}`;
  el.className = remaining < 0 ? "neg" : "pos";
}

function renderCharacteristicPointsGrid() {
  const grid = document.getElementById("pointsGrid");
  if (!grid) return;
  grid.innerHTML = "";

  const budgetRow = document.createElement("div");
  budgetRow.className = "parchotage-budget-row";
  budgetRow.innerHTML = '<span>Points à répartir</span><span id="pointsBudgetValue"></span>';
  grid.appendChild(budgetRow);

  for (const stat of PARCHOTAGE_STATS) {
    const field = document.createElement("label");
    field.className = "parchotage-field parchotage-field-points";
    const span = document.createElement("span");
    span.innerHTML = `<span class="stat-icon">${statIcon(stat)}</span>${escapeHtml(stat)}`;
    const input = document.createElement("input");
    input.type = "number";
    input.min = 0;
    input.value = characteristicPoints[stat] || 0;
    const result = document.createElement("span");
    result.className = "parchotage-points-result";
    result.textContent = `coût : ${statValueToPoolCost(stat, characteristicPoints[stat] || 0)}`;
    input.addEventListener("input", () => {
      let v = parseInt(input.value, 10);
      if (isNaN(v) || v < 0) v = 0;
      const budget = characteristicPointsBudget(getCharLevel());
      const spentOthers = PARCHOTAGE_STATS.filter(s => s !== stat).reduce((sum, s) => sum + statValueToPoolCost(s, characteristicPoints[s]), 0);
      const maxAllowed = maxStatValueForPoolBudget(stat, budget - spentOthers);
      if (v > maxAllowed) v = maxAllowed;
      input.value = v;
      characteristicPoints[stat] = v;
      result.textContent = `coût : ${statValueToPoolCost(stat, v)}`;
      saveCustomization();
      updateCharacteristicPointsBudget();
      renderStats();
      renderPaperdoll();
    });
    const scrolled = document.createElement("button");
    scrolled.type = "button";
    scrolled.className = "parchotage-scrolled";
    scrolled.textContent = permanentStat;
    scrolled.title = `Statistiques permanentes : +${permanentStat} dans les 6 caractéristiques, palier ${PERMANENT_STAT_NAMES[permanentStat]} (un personnage du compte au niveau ${permanentStat}). Cliquer pour changer de palier.`;
    scrolled.setAttribute("aria-haspopup", "menu");
    scrolled.addEventListener("click", (ev) => {
      ev.preventDefault();
      openValueMenu(scrolled, "Bonus", PERMANENT_STAT_STEPS.map(value => ({ value, title: PERMANENT_STAT_NAMES[value] })), permanentStat, setPermanentStat);
    });
    field.appendChild(span);
    field.appendChild(scrolled);
    field.appendChild(input);
    field.appendChild(result);
    grid.appendChild(field);
  }

  updateCharacteristicPointsBudget();
}

// ---------- Stats ----------

function addEffectToTotals(totals, effect, overrideValue) {
  const label = stripSign(effect.label);
  const sign = effect.operator === "-" ? -1 : 1;
  let value;
  if (overrideValue !== undefined) value = overrideValue;
  else if (effect.value !== undefined) value = effect.value;
  else if (effect.min !== undefined && effect.max !== undefined) value = effect.max;
  else if (effect.min !== undefined) value = effect.min;
  else if (effect.max !== undefined) value = effect.max;
  else value = 0;

  totals.set(label, (totals.get(label) || 0) + sign * value);
}

function computeItemStats(equippedMap = equipped, rollOverridesObj = rollOverrides, forgemagieObj = forgemagie) {
  const totals = new Map();
  for (const [uiSlotId, item] of Object.entries(equippedMap)) {
    const effects = item.effects || [];
    effects.forEach((effect, idx) => {
      // Effect_SubPMAttack (effect id 127, label "- PM") is a -1 PM debuff the weapon
      // inflicts on the TARGET when a melee hit lands, not a stat malus on the wearer - it
      // must never reduce the equipping character's own PM total (confirmed by the user,
      // 2026-10-01; still shown in the item's own tooltip via isWeaponBlockEffect, just not
      // counted here).
      if (effect.effectId === 127) return;
      // (a roll saved before the perfect rolls, 2026-12-15, no longer counts on a fixed line)
      const override = effect.min !== effect.max && rollOverridesObj[uiSlotId] ? rollOverridesObj[uiSlotId][idx] : undefined;
      addEffectToTotals(totals, effect, override);
    });
    for (const fm of forgemagieObj[uiSlotId] || []) {
      // Only the forgemagie of the 2026-12-14 redesign counts (rune lines carry label/value); entries saved
      // before it (2.73 manual effects, Stasis runes) stay listed in the item panel but no longer exist in game.
      if (!isFmEntry(fm) || !fm.label) continue;
      // same name as the items' lines ("Dommage Critiques" -> "Dommages Critiques"), or the rune would be a line of its own
      const label = stripSign(fm.label);
      totals.set(label, (totals.get(label) || 0) + fm.value);
    }
  }
  return totals;
}

function computeActiveSets(equippedMap = equipped) {
  const countBySet = new Map();
  for (const item of Object.values(equippedMap)) {
    if (!item.itemSetId || item.itemSetId <= 0) continue;
    countBySet.set(item.itemSetId, (countBySet.get(item.itemSetId) || 0) + 1);
  }

  const result = [];
  for (const [setId, count] of countBySet.entries()) {
    const set = SETS_BY_ID.get(setId);
    if (!set) continue;
    const tier = set.bonuses && set.bonuses[count - 1];
    result.push({ set, count, tierEffects: tier || [] });
  }
  result.sort((a, b) => a.set.name.localeCompare(b.set.name));
  return result;
}

function computeCombinedStats(equippedMap, rollOverridesObj, forgemagieObj, charLevel, characteristicPointsObj, permanentStatValue = permanentStat) {
  const base = computeBaseStats(charLevel);
  const itemTotals = computeItemStats(equippedMap, rollOverridesObj, forgemagieObj);
  const activeSets = computeActiveSets(equippedMap);

  const combined = new Map();
  for (const [label, value] of Object.entries(base)) combined.set(label, value);
  for (const [label, value] of itemTotals) combined.set(label, (combined.get(label) || 0) + value);
  for (const { tierEffects } of activeSets) {
    for (const effect of tierEffects) addEffectToTotals(combined, effect);
  }
  for (const [stat, value] of Object.entries(characteristicPointsObj || {})) {
    if (value) combined.set(stat, (combined.get(stat) || 0) + value);
  }
  for (const stat of PARCHOTAGE_STATS) combined.set(stat, (combined.get(stat) || 0) + permanentStatValue);
  // Characteristic-derived stats (server StatsFields formulas), then the artifact conversions on those totals, then the formulas
  // again on the post-artifact characteristics (an artifact can change Agilité/Sagesse/Chance, which feed those formulas).
  const before = characteristicFormulaBonuses(combined);
  for (const [label, value] of before) combined.set(label, (combined.get(label) || 0) + value);
  applyArtifactBonuses(combined, equippedMap);
  const after = characteristicFormulaBonuses(combined);
  for (const label of new Set([...before.keys(), ...after.keys()])) {
    const diff = (after.get(label) || 0) - (before.get(label) || 0);
    if (diff !== 0) combined.set(label, (combined.get(label) || 0) + diff);
  }
  return combined;
}

// Server-side derived statistics (Game/Actors/Stats/StatsFields.cs): Tacle and Fuite gain Agilité/10, Retrait PA/PM and
// Esquive PA/PM gain Sagesse/10, Prospection gains Chance/10 (each truncated toward zero), and Initiative is the sum of
// Force + Intelligence + Chance + Agilité (items' own Initiative comes on top).
function characteristicFormulaBonuses(totals) {
  const get = (label) => totals.get(label) || 0;
  const tenth = (v) => Math.trunc(v / 10);
  const bonuses = new Map();
  const agility = tenth(get("Agilité")), wisdom = tenth(get("Sagesse")), chance = tenth(get("Chance"));
  for (const label of ["Tacle", "Fuite"]) bonuses.set(label, agility);
  for (const label of ["Retrait PA", "Retrait PM", "Esquive PA", "Esquive PM"]) bonuses.set(label, wisdom);
  bonuses.set("Prospection", chance);
  bonuses.set("Initiative", get("Force") + get("Intelligence") + get("Chance") + get("Agilité"));
  return bonuses;
}

// ---------- Artéfacts (stat conversions, mirror of the server's Game/Custom/Artifacts.cs) ----------
// The artifact's stat changes are computed from the character's totals WITHOUT the artifact's own bonuses, all at once, then added.
// Non-stat artifacts (Shuccube: weapons usable once more per turn; Aurore Pourpre: plays first among allies) only show their description.
const ARTIFACT_PRIMARY = ["Force", "Intelligence", "Chance", "Agilité"];
const ARTIFACT_ELEMENTAL = ["Dommages Terre", "Dommages Feu", "Dommages Eau", "Dommages Air", "Dommages Neutre"];
const ARTIFACT_IDS = {
  larve: 50623, aurorePourpre: 50625, julith: 50626, corbeauNoir: 50627, shuccube: 50628,
  agonie: 50629, percimol: 50630, horloger: 50631, grimacant: 50632, dathura: 50633,
};

function applyArtifactBonuses(combined, equippedMap) {
  const artifact = Object.values(equippedMap || {}).find(it => it && Object.values(ARTIFACT_IDS).includes(it.id));
  if (!artifact) return;

  const get = (label) => combined.get(label) || 0;
  const pos = (v) => (v > 0 ? v : 0);
  const percent = (v, p) => Math.floor(pos(v) * p / 100);
  const half = (v) => Math.floor(pos(v) / 2);
  const deltas = new Map();
  const add = (label, v) => deltas.set(label, (deltas.get(label) || 0) + v);
  // First field wins ties, in list order (same as the server).
  const highest = (fields) => fields.reduce((best, f) => (get(f) > get(best) ? f : best), fields[0]);

  // The highest other primary stat adds 50% of its amount to the target; the highest other elemental damage adds 50% to each target.
  const boost = (target, damageTargets) => {
    add(target, half(get(highest(ARTIFACT_PRIMARY.filter(f => f !== target)))));
    const amount = half(get(highest(ARTIFACT_ELEMENTAL.filter(f => !damageTargets.includes(f)))));
    for (const d of damageTargets) add(d, amount);
  };
  // The highest of the group loses 35%, which is added to each of the others.
  const redistribute = (group) => {
    const best = highest(group);
    const amount = percent(get(best), 35);
    if (amount <= 0) return;
    for (const f of group) add(f, f === best ? -amount : amount);
  };

  switch (artifact.id) {
    case ARTIFACT_IDS.percimol: boost("Force", ["Dommages Terre", "Dommages Neutre"]); break;
    case ARTIFACT_IDS.agonie: boost("Chance", ["Dommages Eau"]); break;
    case ARTIFACT_IDS.horloger: boost("Intelligence", ["Dommages Feu"]); break;
    case ARTIFACT_IDS.grimacant: boost("Agilité", ["Dommages Air"]); break;
    case ARTIFACT_IDS.larve: redistribute(ARTIFACT_PRIMARY); redistribute(ARTIFACT_ELEMENTAL); break;
    case ARTIFACT_IDS.julith:
      add("Retrait PM", percent(get("Retrait PA"), 30));
      add("Retrait PA", percent(get("Retrait PM"), 30));
      add("Esquive PM", percent(get("Esquive PA"), 30));
      add("Esquive PA", percent(get("Esquive PM"), 30));
      break;
    case ARTIFACT_IDS.dathura:
      add("Fuite", percent(get("Tacle"), 50));
      add("Tacle", percent(get("Fuite"), 50));
      break;
    case ARTIFACT_IDS.corbeauNoir: {
      // Conversion: the converted statistic loses everything it had.
      const crit = get("% Critique"), critDamage = get("Dommages Critiques"), pushDamage = get("Dommages Poussée");
      if (crit > 0) { add("Puissance", crit * 5); add("% Critique", -crit); }
      if (critDamage > 0) { add("Dommages", Math.trunc(critDamage / 2)); add("Dommages Critiques", -critDamage); }
      if (pushDamage > 0) { add("Dommages", Math.trunc(pushDamage / 3)); add("Dommages Poussée", -pushDamage); }
      break;
    }
  }
  for (const [label, v] of deltas) if (v !== 0) combined.set(label, get(label) + v);
}

function sortStatEntries(entries) {
  return entries.sort((a, b) => {
    const ia = STAT_ORDER.indexOf(a[0]);
    const ib = STAT_ORDER.indexOf(b[0]);
    const ra = ia === -1 ? STAT_ORDER.length : ia;
    const rb = ib === -1 ? STAT_ORDER.length : ib;
    return ra !== rb ? ra - rb : a[0].localeCompare(b[0]);
  });
}

function renderStats() {
  const combined = computeCombinedStats(equipped, rollOverrides, forgemagie, getCharLevel(), characteristicPoints);
  const activeSets = computeActiveSets(equipped);

  const statsEl = document.getElementById("statsContent");
  statsEl.innerHTML = "";
  const sortedEntries = sortStatEntries([...combined.entries()].filter(([label, v]) => v !== 0 && !isWeaponEffect(label)));
  if (sortedEntries.length === 0) {
    statsEl.innerHTML = '<div class="stat-empty">Équipez un objet pour voir les statistiques.</div>';
  } else {
    for (const [label, value] of sortedEntries) {
      const row = document.createElement("div");
      row.className = "stat-row";
      const icon = statIcon(label);
      row.innerHTML = `<span>${icon ? `<span class="stat-icon">${icon}</span>` : ""}${escapeHtml(label)}</span><span class="val ${value >= 0 ? "pos" : "neg"}">${value >= 0 ? "+" : ""}${value}</span>`;
      statsEl.appendChild(row);
    }
  }

  const setsEl = document.getElementById("setsContent");
  setsEl.innerHTML = "";
  if (activeSets.length === 0) {
    setsEl.innerHTML = '<div class="stat-empty">Aucune panoplie en cours.</div>';
  } else {
    for (const { set, count, tierEffects } of activeSets) {
      const block = document.createElement("div");
      block.className = "set-block" + (tierEffects.length > 0 ? " active" : "");
      const title = document.createElement("div");
      title.className = "set-title";
      title.innerHTML = `<span>${escapeHtml(set.name)}</span><span class="set-count">${count}/${set.itemIds.length}</span>`;
      block.appendChild(title);

      if (tierEffects.length > 0) {
        const eff = document.createElement("div");
        eff.className = "item-effects";
        eff.innerHTML = effectsGridHtml(tierEffects);
        block.appendChild(eff);
      } else {
        const none = document.createElement("div");
        none.className = "stat-empty";
        none.textContent = "Pas encore de bonus à ce nombre de pièces.";
        block.appendChild(none);
      }
      setsEl.appendChild(block);
    }
  }
}

// ---------- Atelier ----------

function openAtelierModal() {
  renderAtelierModal();
  document.getElementById("atelierModalOverlay").classList.remove("hidden");
}

function closeAtelierModal() {
  document.getElementById("atelierModalOverlay").classList.add("hidden");
}

/** Single checklist: icon, name, drop monster, drop rate (+ Stasis badge when applicable),
 * then a validate checkmark that moves the row to the "Fait" column, greyed out. Clicking the
 * checkmark again on a done row moves it back. Replaces the old recipe/resource breakdown -
 * the Atelier now just tracks where to farm each item sent to it, not what it costs to craft. */
function renderAtelierModal() {
  const body = document.getElementById("atelierModalBody");
  body.innerHTML = "";

  const ids = [...new Set(atelierOrder)].filter(id => ITEMS_BY_ID.has(id));
  if (ids.length === 0) {
    body.innerHTML = '<div class="stat-empty">Aucun objet envoyé en atelier. Cliquez sur l\'icône marteau à côté d\'un objet équipé (ou celle au centre de la case vide à gauche des coiffes) pour l\'ajouter ici.</div>';
    return;
  }
  ids.sort((a, b) => ITEMS_BY_ID.get(a).name.localeCompare(ITEMS_BY_ID.get(b).name));

  const wrap = document.createElement("div");
  wrap.className = "atelier-drop-view";

  const colLeft = document.createElement("div");
  colLeft.className = "atelier-drop-col";
  const colLeftTitle = document.createElement("div");
  colLeftTitle.className = "atelier-drop-col-title";
  colLeftTitle.textContent = "À faire";
  const colLeftList = document.createElement("div");
  colLeftList.className = "atelier-drop-col-list";
  const colLeftEmpty = document.createElement("div");
  colLeftEmpty.className = "stat-empty hidden";
  colLeftEmpty.textContent = "Tout est fait !";
  colLeft.append(colLeftTitle, colLeftList, colLeftEmpty);

  const colRight = document.createElement("div");
  colRight.className = "atelier-drop-col";
  const colRightTitle = document.createElement("div");
  colRightTitle.className = "atelier-drop-col-title";
  colRightTitle.textContent = "Fait";
  const colRightList = document.createElement("div");
  colRightList.className = "atelier-drop-col-list";
  const colRightEmpty = document.createElement("div");
  colRightEmpty.className = "stat-empty hidden";
  colRightEmpty.textContent = "Rien de validé pour l'instant.";
  colRight.append(colRightTitle, colRightList, colRightEmpty);

  for (const itemId of ids) {
    const item = ITEMS_BY_ID.get(itemId);
    const done = !!atelierDone[itemId];
    (done ? colRightList : colLeftList).appendChild(renderAtelierDropRow(item, done));
  }

  colLeftEmpty.classList.toggle("hidden", colLeftList.children.length > 0);
  colRightEmpty.classList.toggle("hidden", colRightList.children.length > 0);

  const note = document.createElement("div");
  note.className = "atelier-drop-note";
  note.textContent = "Taux de base par monstre battu, avant la prospection, les challenges et la Stasis. Un succès requis compte pour tout le compte.";
  body.appendChild(note);

  wrap.append(colLeft, colRight);
  body.appendChild(wrap);
}

const dropRateText = rate => `${String(rate).replace(".", ",")} %`;

/** Names of monsters, once each (several game monsters can share a name). */
function dropMonsterNames(ids) {
  return [...new Set(ids.map(id => DROPS.monstres[id] || `Monstre ${id}`))];
}

/** What the exchange NPC of a familier or montilier asks, "icon × quantity", next to the atelier button; null for any other item. */
function exchangeCostEl(item) {
  const src = (DROPS.objets[item.id] || []).find(s => s.s === "echange");
  if (!src) return null;
  const cost = document.createElement("span");
  cost.className = "exchange-cost";
  for (const [id, name, count] of src.x) {
    const from = DROPS.ressources[id];
    const part = document.createElement("span");
    part.className = "exchange-cost-item";
    part.title = `${count} × ${name}\nÀ échanger auprès de ${src.p}, ${src.l}${from ? `\nObtenu sur : ${dropMonsterNames(from).join(", ")}` : ""}`;
    part.innerHTML = `<img src="icons/ressources/${id}.png" alt="${escapeHtml(name)}"><span>${count}</span>`;
    cost.appendChild(part);
  }
  return cost;
}

/** How an item is obtained, one entry per source: { who, rate, details }. */
function itemSources(item) {
  const sources = (DROPS.objets[item.id] || []).map(src => {
    // A legendary artefact: one of the two boxes the Gobribe sells for dream fragments (Songes infinis).
    if (src.s === "boite") {
      return { who: `${src.b} : 1 chance sur ${src.t}`, rate: "", details: [
        `Boîte vendue par ${src.p} dans le plan astral, ${src.n.toLocaleString("fr-FR")} bribes de rêve. Elle donne un Artéfact Légendaire ${src.g} au hasard parmi ${src.t}.`,
        "Les bribes de rêve se gagnent en terminant un songe infini, au combat « Fin du rêve » (page Songe du Wiki).",
      ] };
    }
    if (src.s === "echange") {
      const details = [`${src.p}, ${src.l}`];
      for (const [id, name] of src.x) {
        const from = DROPS.ressources[id];
        if (from) details.push(`${name} : 100 % sur ${dropMonsterNames(from).join(", ")}`);
      }
      return { who: `Échange : ${src.x.map(([, name, n]) => `${n} × ${name}`).join(" + ")}`, rate: "", details };
    }
    const names = dropMonsterNames(src.m);
    const details = [];
    if (names.length > 2) details.push(`Monstres : ${names.join(", ")}`);
    if (DROPS.conditions[src.c]) details.push(DROPS.conditions[src.c]);
    const who = names.length > 2 ? `${names.slice(0, 2).join(", ")} et ${names.length - 2} autre${names.length > 3 ? "s" : ""}` : names.join(", ");
    return { who, rate: dropRateText(src.r), details };
  });
  if (sources.length > 0) return sources;
  // Generation 0 (Dragodinde à Plumes, Dragodinde en armure): neither wild nor born in a paddock.
  if (["Dragodinde", "Muldo", "Volkorne"].includes(item.typeName) && ![33000, 33035].includes(item.id)) return [{ who: "Élevage", rate: "", details: ["Battre une monture sauvage la donne ; les autres naissent dans les enclos."] }];
  return [{ who: "Obtention à venir", rate: "", details: [] }];
}

function renderAtelierDropRow(item, done) {
  const row = document.createElement("div");
  row.className = "atelier-drop-row" + (done ? " done" : "");

  const removeBtn = document.createElement("button");
  removeBtn.type = "button";
  removeBtn.className = "atelier-card-remove-btn";
  removeBtn.textContent = "×";
  removeBtn.title = "Retirer de l'atelier";
  removeBtn.addEventListener("click", () => removeItemFromAtelier(item.id));
  row.appendChild(removeBtn);

  row.appendChild(itemIconEl(item, "🔨", "item-icon"));

  const info = document.createElement("div");
  info.className = "atelier-drop-info";
  const name = document.createElement("div");
  name.className = "atelier-drop-name";
  name.textContent = item.name;
  info.appendChild(name);
  for (const source of itemSources(item)) {
    const line = document.createElement("div");
    line.className = "atelier-drop-source";
    const who = document.createElement("span");
    who.className = "atelier-drop-monster";
    who.textContent = source.who;
    line.appendChild(who);
    if (source.rate) {
      const rate = document.createElement("span");
      rate.className = "atelier-drop-rate";
      rate.textContent = source.rate;
      line.appendChild(rate);
    }
    info.appendChild(line);
    for (const text of source.details) {
      const detail = document.createElement("div");
      detail.className = "atelier-drop-detail";
      detail.textContent = text;
      info.appendChild(detail);
    }
  }
  row.appendChild(info);

  const validateBtn = document.createElement("button");
  validateBtn.type = "button";
  validateBtn.className = "atelier-validate-btn" + (done ? " done" : "");
  validateBtn.title = done ? "Remettre dans la liste à faire" : "Valider";
  validateBtn.textContent = "✓";
  validateBtn.addEventListener("click", () => {
    atelierDone[item.id] = !done;
    saveAtelier();
    renderAtelierModal();
  });
  row.appendChild(validateBtn);

  return row;
}

// "items" or "sets" - which list the modal's shared "Démasquer tout" button acts on.
let hiddenModalMode = null;

/** Hidden items belonging to the currently browsed category (dofus/trophée and familier/monture each share one ITEMS_BY_SLOT bucket, split via itemMatchesCategory). */
function hiddenItemsInCurrentCategory() {
  const bucket = activeCategory === "trophee" || activeCategory === "prysmaradite" || activeCategory === "dofus" ? "dofus"
    : activeCategory === "monture" || activeCategory === "montilier" || activeCategory === "familiersTous" ? "familier"
    : activeCategory;
  return (ITEMS_BY_SLOT.get(bucket) || []).filter(i => hiddenItemIds.has(i.id) && itemMatchesCategory(i, activeCategory));
}

function updateHiddenButtonsLabel() {
  const itemsBtn = document.getElementById("hiddenItemsBtn");
  if (itemsBtn) itemsBtn.textContent = `Cachés (${hiddenItemsInCurrentCategory().length})`;

  const setsBtn = document.getElementById("hiddenSetsBtn");
  if (setsBtn) setsBtn.textContent = `Cachées (${hiddenSetIds.size})`;
}

function openHiddenItemsModal() {
  hiddenModalMode = "items";
  document.getElementById("hiddenModalTitle").textContent = "Objets cachés";
  renderHiddenModalBody();
  document.getElementById("hiddenModalOverlay").classList.remove("hidden");
}

function openHiddenSetsModal() {
  hiddenModalMode = "sets";
  document.getElementById("hiddenModalTitle").textContent = "Panoplies cachées";
  renderHiddenModalBody();
  document.getElementById("hiddenModalOverlay").classList.remove("hidden");
}

function closeHiddenModal() {
  document.getElementById("hiddenModalOverlay").classList.add("hidden");
}

/** Persists across re-renders of the weapon damage modal (not saved with the build - a display-only toggle for this panel). */
let weaponMasteryEnabled = true;

function openWeaponDamageModal() {
  const weapon = fmItemAsWorn("arme", equipped["arme"]);
  const body = document.getElementById("weaponDamageModalBody");
  body.innerHTML = "";

  if (!weapon) {
    body.innerHTML = '<div class="stat-empty">Équipez une arme pour voir la simulation de dégâts.</div>';
    document.getElementById("weaponDamageModalOverlay").classList.remove("hidden");
    return;
  }

  const sim = computeWeaponDamageSimulation(weapon, weaponMasteryEnabled);

  const paramsItems = [paramIconItem("PA", `${weapon.apCost} PA`)];
  if (weapon.minRange !== undefined && weapon.weaponRange !== undefined) {
    const rangeText = weapon.minRange === weapon.weaponRange ? `Portée ${weapon.weaponRange}` : `Portée ${weapon.minRange}-${weapon.weaponRange}`;
    paramsItems.push(paramIconItem("Portée", rangeText));
  }
  let critText;
  if (sim.hasCritVariant) {
    critText = `Critique ${sim.critRate}%`;
    if (weapon.criticalHitBonus) critText += ` (+${weapon.criticalHitBonus} Dommages de base)`;
  } else {
    critText = "Pas de critique";
  }
  paramsItems.push(paramIconItem("% Critique", critText));
  if (weapon.maxCastPerTurn) paramsItems.push(plainParamItem(`${weapon.maxCastPerTurn} utilisation${weapon.maxCastPerTurn > 1 ? "s" : ""} par tour`));

  const card = document.createElement("div");
  card.className = "spell-card";
  card.innerHTML = `
    <div class="spell-card-header">
      <div>
        <div class="spell-card-title">${escapeHtml(weapon.name)}</div>
        <div class="spell-card-level">Niveau ${weapon.level}</div>
      </div>
    </div>
    <div class="mastery-toggle-row">
      <button type="button" class="mastery-toggle-btn${weaponMasteryEnabled ? " active" : ""}" data-mastery="1">Maîtrise des armes</button>
      <button type="button" class="mastery-toggle-btn${weaponMasteryEnabled ? "" : " active"}" data-mastery="0">Pas de Maîtrise</button>
    </div>
    ${damageSectionHtml(sim)}
    <hr class="spell-card-hr">
    <div class="spell-card-params">
      ${paramsItems.join("")}
    </div>
    <hr class="spell-card-hr">
    <div class="spell-card-effects">${effectsGridHtml((weapon.effects || []).filter(e => e.effectId !== 5), { specialSpellName: weapon.specialSpellName, specialSpellDescription: weapon.specialSpellDescription })}</div>
  `;
  wireDamageToggle(card);
  card.querySelectorAll(".mastery-toggle-btn").forEach(btn => {
    btn.addEventListener("click", () => {
      weaponMasteryEnabled = btn.dataset.mastery === "1";
      openWeaponDamageModal();
    });
  });
  body.appendChild(card);
  document.getElementById("weaponDamageModalOverlay").classList.remove("hidden");
}

function closeWeaponDamageModal() {
  document.getElementById("weaponDamageModalOverlay").classList.add("hidden");
}

// ---------- Item PA-PM ----------

// Montures/familiers/dofus/trophées excluded per user request - "monture"/"familier" both
// carry raw slot "dragodinde"/"familier" (see dataSlotForItem's grouping), "dofus" slot
// covers both regular dofus and trophées (distinguished only by typeId elsewhere).
const PA_PM_EXCLUDED_SLOTS = new Set(["familier", "dragodinde", "dofus"]);

function isPaFilterItem(item) {
  // Special case per user request: "Collier de Bavdur" (+2 PA) is the one amulette allowed
  // in the PA list even though it fails the "not amulette" rule below.
  if (item.id === 22214) return true;
  // Same for "Le crochet" (+2 PA, notre objet 910183), demande du 2026-12-29.
  if (item.id === 910183) return true;
  if (item.slot === "amulette" || PA_PM_EXCLUDED_SLOTS.has(item.slot)) return false;
  return (item.effects || []).some(e => stripSign(e.label) === "PA" && getEffectComparableValue(e) > 0);
}

function isPmFilterItem(item) {
  if (PA_PM_EXCLUDED_SLOTS.has(item.slot)) return false;
  // Special case per user request: Bottes Dogues (+2 PM) is the one boot allowed in the
  // PM list even though it fails both the "not bottes" and "exactly +1" rules below.
  if (item.name === "Bottes Dogues") return true;
  if (item.slot === "bottes") return false;
  return (item.effects || []).some(e => stripSign(e.label) === "PM" && getEffectComparableValue(e) === 1);
}

function openPaPmPicker() {
  document.getElementById("paPmPickerModalOverlay").classList.remove("hidden");
}

function closePaPmPicker() {
  document.getElementById("paPmPickerModalOverlay").classList.add("hidden");
}

/** Same filter set as the main item browser, kept in its own state so opening this panel never disturbs the main browser's filters. */
let paPmActiveKind = "pa";
let paPmNoPanoFilterActive = false;
let paPmWithPanoFilterActive = false;
let paPmActiveStatFilters = [];
/** Slot chips (OR logic: any selected slot matches, all shown when none selected) - no "Bouclier", per user request. */
const PA_PM_SLOT_FILTER_DEFS = [
  { key: "coiffe", label: "Coiffe" },
  { key: "cape", label: "Cape" },
  { key: "amulette", label: "Amulette" },
  { key: "anneau", label: "Anneau" },
  { key: "arme", label: "Arme" },
  { key: "ceinture", label: "Ceinture" },
  { key: "bottes", label: "Bottes" },
];
let paPmActiveSlotFilters = new Set();

function renderPaPmSlotFilterChips() {
  const row = document.getElementById("paPmSlotFilterRow");
  row.innerHTML = "";
  for (const def of PA_PM_SLOT_FILTER_DEFS) {
    const chip = document.createElement("button");
    chip.type = "button";
    chip.className = "filter-chip";
    chip.textContent = def.label;
    chip.addEventListener("click", () => {
      if (paPmActiveSlotFilters.has(def.key)) paPmActiveSlotFilters.delete(def.key);
      else paPmActiveSlotFilters.add(def.key);
      chip.classList.toggle("active", paPmActiveSlotFilters.has(def.key));
      renderPaPmList();
    });
    row.appendChild(chip);
  }
}

function populatePaPmStatFilterSelect() {
  const select = document.getElementById("paPmStatFilterSelect");
  const options = sortStatEntries(EFFECT_LABELS.filter(l => !isWeaponEffect(l)).map(l => [l])).map(([l]) => l);
  select.innerHTML = options.map(l => `<option value="${escapeHtml(l)}">${escapeHtml(l)}</option>`).join("");
}

function addPaPmStatFilter() {
  const stat = document.getElementById("paPmStatFilterSelect").value;
  const minValue = parseInt(document.getElementById("paPmStatFilterValue").value, 10) || 0;
  if (!stat) return;
  const existingIdx = paPmActiveStatFilters.findIndex(f => f.stat === stat);
  if (existingIdx >= 0) paPmActiveStatFilters[existingIdx].minValue = minValue;
  else paPmActiveStatFilters.push({ stat, minValue });
  renderPaPmActiveStatFilters();
  renderPaPmList();
}

function removePaPmStatFilter(stat) {
  paPmActiveStatFilters = paPmActiveStatFilters.filter(f => f.stat !== stat);
  renderPaPmActiveStatFilters();
  renderPaPmList();
}

function renderPaPmActiveStatFilters() {
  const container = document.getElementById("paPmActiveStatFilters");
  container.innerHTML = "";
  for (const f of paPmActiveStatFilters) {
    const chip = document.createElement("span");
    chip.className = "stat-filter-chip";
    const label = document.createElement("span");
    label.innerHTML = `${statIcon(f.stat)} ${escapeHtml(f.stat)} ≥ `;
    chip.appendChild(label);
    const valueInput = document.createElement("input");
    valueInput.type = "number";
    valueInput.className = "stat-filter-chip-value";
    valueInput.value = f.minValue;
    valueInput.addEventListener("input", () => {
      const v = parseInt(valueInput.value, 10);
      f.minValue = isNaN(v) ? 0 : v;
      renderPaPmList();
    });
    chip.appendChild(valueInput);
    const rm = document.createElement("button");
    rm.type = "button";
    rm.textContent = "×";
    rm.title = "Retirer ce filtre";
    rm.addEventListener("click", () => removePaPmStatFilter(f.stat));
    chip.appendChild(rm);
    container.appendChild(chip);
  }
}

function itemMatchesPaPmStatFilters(item) {
  if (paPmActiveStatFilters.length === 0) return true;
  return paPmActiveStatFilters.every(({ stat, minValue }) =>
    (item.effects || []).some(eff => stripSign(eff.label) === stat && getEffectComparableValue(eff) >= minValue)
  );
}

function openPaPmList(kind) {
  closePaPmPicker();
  paPmActiveKind = kind;
  document.getElementById("paPmListModalTitle").textContent = kind === "pa" ? "Items PA" : "Items PM";
  document.getElementById("paPmSearchInput").value = "";
  document.getElementById("paPmLevelMinInput").value = "";
  // Pre-set to the character's own level (not left empty) - per user request, so the
  // list starts scoped to items the character could actually equip.
  document.getElementById("paPmLevelMaxInput").value = getCharLevel();
  document.getElementById("paPmSortSelect").value = "level-desc";
  paPmNoPanoFilterActive = false;
  paPmWithPanoFilterActive = false;
  paPmActiveStatFilters = [];
  paPmActiveSlotFilters = new Set();
  document.getElementById("paPmNoPanoFilterBtn").classList.remove("active");
  document.getElementById("paPmWithPanoFilterBtn").classList.remove("active");
  populatePaPmStatFilterSelect();
  renderPaPmActiveStatFilters();
  renderPaPmSlotFilterChips();
  document.getElementById("paPmListModalOverlay").classList.remove("hidden");
  renderPaPmList();
}

function renderPaPmList() {
  if (document.getElementById("paPmListModalOverlay").classList.contains("hidden")) return;
  const search = document.getElementById("paPmSearchInput").value.trim().toLowerCase();
  const sort = document.getElementById("paPmSortSelect").value;
  const levelMin = parseInt(document.getElementById("paPmLevelMinInput").value, 10);
  const levelMax = parseInt(document.getElementById("paPmLevelMaxInput").value, 10);

  const kindFilter = paPmActiveKind === "pa" ? isPaFilterItem : isPmFilterItem;
  let items = ITEMS.filter(kindFilter);
  if (search) items = items.filter(i => i.name.toLowerCase().includes(search));
  if (!isNaN(levelMin)) items = items.filter(i => i.level >= levelMin);
  if (!isNaN(levelMax)) items = items.filter(i => i.level <= levelMax);
  if (paPmNoPanoFilterActive) items = items.filter(i => !i.itemSetId || i.itemSetId <= 0);
  if (paPmWithPanoFilterActive) items = items.filter(i => i.itemSetId && i.itemSetId > 0);
  if (paPmActiveSlotFilters.size > 0) items = items.filter(i => paPmActiveSlotFilters.has(i.slot));
  items = items.filter(itemMatchesPaPmStatFilters);

  if (sort === "level-asc") items.sort((a, b) => a.level - b.level || byName(a, b));
  else if (sort === "level-desc") items.sort((a, b) => b.level - a.level || byName(a, b));
  else items.sort((a, b) => a.name.localeCompare(b.name));

  const body = document.getElementById("paPmListModalBody");
  body.innerHTML = "";
  if (items.length === 0) {
    body.innerHTML = '<div class="stat-empty">Aucun objet trouvé.</div>';
    return;
  }
  const charLevel = getCharLevel();
  const frag = document.createDocumentFragment();
  for (const item of items) {
    const matchingSlotIds = UI_SLOTS.filter(s => s.dataSlot === item.slot).map(s => s.id);
    const isEquipped = matchingSlotIds.some(id => equipped[id] && equipped[id].id === item.id);
    frag.appendChild(renderItemCard(item, isEquipped, charLevel));
  }
  body.appendChild(frag);
}

function closePaPmList() {
  document.getElementById("paPmListModalOverlay").classList.add("hidden");
}

// ---------- Tout l'équipement (browse every equipable slot type at once, click equips to
// the item's own logical slot - same click-to-equip fallback the PA/PM list already relies
// on, see renderItemCard/findUiSlotForItem) ----------
const ALL_EQUIP_SLOT_FILTER_DEFS = [
  { key: "coiffe", label: "Coiffe" },
  { key: "cape", label: "Cape" },
  { key: "amulette", label: "Amulette" },
  { key: "anneau", label: "Anneau" },
  { key: "ceinture", label: "Ceinture" },
  { key: "bottes", label: "Bottes" },
  { key: "arme", label: "Arme" },
  { key: "bouclier", label: "Bouclier" },
];
const ALL_EQUIP_SLOT_TYPES = new Set(ALL_EQUIP_SLOT_FILTER_DEFS.map(d => d.key));

let allEquipNoPanoFilterActive = false;
let allEquipWithPanoFilterActive = false;
let allEquipActiveStatFilters = [];
let allEquipActiveSlotFilters = new Set();

function renderAllEquipSlotFilterChips() {
  const row = document.getElementById("allEquipSlotFilterRow");
  row.innerHTML = "";
  for (const def of ALL_EQUIP_SLOT_FILTER_DEFS) {
    const chip = document.createElement("button");
    chip.type = "button";
    chip.className = "filter-chip";
    chip.textContent = def.label;
    chip.addEventListener("click", () => {
      if (allEquipActiveSlotFilters.has(def.key)) allEquipActiveSlotFilters.delete(def.key);
      else allEquipActiveSlotFilters.add(def.key);
      chip.classList.toggle("active", allEquipActiveSlotFilters.has(def.key));
      renderAllEquipList();
    });
    row.appendChild(chip);
  }
}

function populateAllEquipStatFilterSelect() {
  const select = document.getElementById("allEquipStatFilterSelect");
  const options = sortStatEntries(EFFECT_LABELS.filter(l => !isWeaponEffect(l)).map(l => [l])).map(([l]) => l);
  select.innerHTML = options.map(l => `<option value="${escapeHtml(l)}">${escapeHtml(l)}</option>`).join("");
}

function addAllEquipStatFilter() {
  const stat = document.getElementById("allEquipStatFilterSelect").value;
  const minValue = parseInt(document.getElementById("allEquipStatFilterValue").value, 10) || 0;
  if (!stat) return;
  const existingIdx = allEquipActiveStatFilters.findIndex(f => f.stat === stat);
  if (existingIdx >= 0) allEquipActiveStatFilters[existingIdx].minValue = minValue;
  else allEquipActiveStatFilters.push({ stat, minValue });
  renderAllEquipActiveStatFilters();
  renderAllEquipList();
}

function removeAllEquipStatFilter(stat) {
  allEquipActiveStatFilters = allEquipActiveStatFilters.filter(f => f.stat !== stat);
  renderAllEquipActiveStatFilters();
  renderAllEquipList();
}

function renderAllEquipActiveStatFilters() {
  const container = document.getElementById("allEquipActiveStatFilters");
  container.innerHTML = "";
  for (const f of allEquipActiveStatFilters) {
    const chip = document.createElement("span");
    chip.className = "stat-filter-chip";
    const label = document.createElement("span");
    label.innerHTML = `${statIcon(f.stat)} ${escapeHtml(f.stat)} ≥ `;
    chip.appendChild(label);
    const valueInput = document.createElement("input");
    valueInput.type = "number";
    valueInput.className = "stat-filter-chip-value";
    valueInput.value = f.minValue;
    valueInput.addEventListener("input", () => {
      const v = parseInt(valueInput.value, 10);
      f.minValue = isNaN(v) ? 0 : v;
      renderAllEquipList();
    });
    chip.appendChild(valueInput);
    const rm = document.createElement("button");
    rm.type = "button";
    rm.textContent = "×";
    rm.title = "Retirer ce filtre";
    rm.addEventListener("click", () => removeAllEquipStatFilter(f.stat));
    chip.appendChild(rm);
    container.appendChild(chip);
  }
}

function itemMatchesAllEquipStatFilters(item) {
  if (allEquipActiveStatFilters.length === 0) return true;
  return allEquipActiveStatFilters.every(({ stat, minValue }) =>
    (item.effects || []).some(eff => stripSign(eff.label) === stat && getEffectComparableValue(eff) >= minValue)
  );
}

function openAllEquipList() {
  // Cleared so the item-card click handler always falls back to findUiSlotForItem(item)
  // (the item's own logical slot) rather than a stale activeUiSlot from an earlier
  // single-slot browse that might coincidentally share the same dataSlot.
  activeUiSlot = null;
  document.getElementById("allEquipSearchInput").value = "";
  document.getElementById("allEquipLevelMinInput").value = "";
  document.getElementById("allEquipLevelMaxInput").value = getCharLevel();
  document.getElementById("allEquipSortSelect").value = "level-desc";
  allEquipNoPanoFilterActive = false;
  allEquipWithPanoFilterActive = false;
  allEquipActiveStatFilters = [];
  allEquipActiveSlotFilters = new Set();
  document.getElementById("allEquipNoPanoFilterBtn").classList.remove("active");
  document.getElementById("allEquipWithPanoFilterBtn").classList.remove("active");
  populateAllEquipStatFilterSelect();
  renderAllEquipActiveStatFilters();
  renderAllEquipSlotFilterChips();
  document.getElementById("allEquipModalOverlay").classList.remove("hidden");
  renderAllEquipList();
}

function renderAllEquipList() {
  if (document.getElementById("allEquipModalOverlay").classList.contains("hidden")) return;
  const search = document.getElementById("allEquipSearchInput").value.trim().toLowerCase();
  const sort = document.getElementById("allEquipSortSelect").value;
  const levelMin = parseInt(document.getElementById("allEquipLevelMinInput").value, 10);
  const levelMax = parseInt(document.getElementById("allEquipLevelMaxInput").value, 10);

  let items = ITEMS.filter(i => ALL_EQUIP_SLOT_TYPES.has(i.slot));
  if (search) items = items.filter(i => i.name.toLowerCase().includes(search));
  if (!isNaN(levelMin)) items = items.filter(i => i.level >= levelMin);
  if (!isNaN(levelMax)) items = items.filter(i => i.level <= levelMax);
  if (allEquipNoPanoFilterActive) items = items.filter(i => !i.itemSetId || i.itemSetId <= 0);
  if (allEquipWithPanoFilterActive) items = items.filter(i => i.itemSetId && i.itemSetId > 0);
  if (allEquipActiveSlotFilters.size > 0) items = items.filter(i => allEquipActiveSlotFilters.has(i.slot));
  items = items.filter(itemMatchesAllEquipStatFilters);

  if (sort === "level-asc") items.sort((a, b) => a.level - b.level || byName(a, b));
  else if (sort === "level-desc") items.sort((a, b) => b.level - a.level || byName(a, b));
  else items.sort((a, b) => a.name.localeCompare(b.name));

  const body = document.getElementById("allEquipModalBody");
  body.innerHTML = "";
  if (items.length === 0) {
    body.innerHTML = '<div class="stat-empty">Aucun objet trouvé.</div>';
    return;
  }
  const charLevel = getCharLevel();
  const frag = document.createDocumentFragment();
  for (const item of items) {
    const matchingSlotIds = UI_SLOTS.filter(s => s.dataSlot === item.slot).map(s => s.id);
    const isEquipped = matchingSlotIds.some(id => equipped[id] && equipped[id].id === item.id);
    frag.appendChild(renderItemCard(item, isEquipped, charLevel));
  }
  body.appendChild(frag);
}

function closeAllEquipList() {
  document.getElementById("allEquipModalOverlay").classList.add("hidden");
}

// ---------- Classe / sorts ----------

function openClassPicker() {
  const body = document.getElementById("classPickerModalBody");
  body.innerHTML = "";
  for (const breed of BREEDS) {
    const btn = document.createElement("button");
    btn.type = "button";
    btn.className = "category-choice-btn";
    btn.innerHTML = `<span>${escapeHtml(breed.name)}</span>`;
    btn.addEventListener("click", () => {
      closeClassPicker();
      currentLineageId = null; // the first lineage of the class
      openClassSpells(breed.id);
    });
    body.appendChild(btn);
  }
  document.getElementById("classPickerModalOverlay").classList.remove("hidden");
}

function closeClassPicker() {
  document.getElementById("classPickerModalOverlay").classList.add("hidden");
}

/** Class level at which the spell (or this variant of it) is learnt. */
function spellUnlockLevel(spell) {
  if (spell.obtainLevel) return spell.obtainLevel;
  return spell.grades && spell.grades.length ? Math.min(...spell.grades.map(g => g.minPlayerLevel)) : 1;
}

/** Picks the highest grade unlocked at or below the character's level, falling back to the lowest grade if the character hasn't reached the spell's first grade yet. */
function pickGradeForLevel(spell, level) {
  if (!spell.grades || spell.grades.length === 0) return null;
  const eligible = spell.grades.filter(g => g.minPlayerLevel <= level);
  if (eligible.length > 0) return eligible[eligible.length - 1];
  return spell.grades[0];
}

function gradeTabsHtml(spell, activeGrade) {
  if (!spell.grades || spell.grades.length <= 1) return "";
  return `<div class="spell-card-grades">${spell.grades.map((g, i) =>
    `<span class="spell-card-grade${g === activeGrade ? " active" : ""}">${i + 1}</span>`).join("")}</div>`;
}

/** One params-list bullet, using the same stat icon as everywhere else instead of a plain "•" when one exists for statLabel. */
function paramIconItem(statLabel, text) {
  const icon = statIcon(statLabel);
  return `<div class="spell-card-params-item${icon ? " has-icon" : ""}">${icon ? `<span class="stat-icon">${icon}</span>` : ""}${escapeHtml(text)}</div>`;
}

/** Same bullet style, no icon - for params with no matching stat (Portée modifiable, Lancer en ligne, ...). */
function plainParamItem(text) {
  return `<div class="spell-card-params-item">${escapeHtml(text)}</div>`;
}

/** Client-tooltip "Zone d'effet : <icon> croix de 1 case" line (grade.zone = { icon, text } from the exporter). */
function zoneLineHtml(zone) {
  if (!zone) return "";
  return `<div class="spell-card-zone"><span class="spell-card-zone-label">Zone d'effet :</span><img class="spell-card-zone-icon" src="icons/areas/${escapeHtml(zone.icon)}.png" alt=""><span>${escapeHtml(zone.text)}</span></div>`;
}

function renderSpellVariantCard(spell, level, simOpts) {
  const grade = pickGradeForLevel(spell, level);
  const card = document.createElement("div");
  card.className = "spell-card";
  if (!grade) {
    card.innerHTML = `<div class="spell-card-title">${escapeHtml(spell.name + idSuffix(spell.id))}</div><div class="stat-empty">Aucune donnée de grade.</div>`;
    return card;
  }

  // greyed out while the character's level does not give it yet ; its first grade is shown
  const unlockLevel = spellUnlockLevel(spell);
  const locked = level < unlockLevel;
  if (locked) card.classList.add("spell-card-locked");

  const sim = computeSpellGradeDamageSimulation(grade, simOpts);
  // "Repousse de X case(s)" is already represented as the computed "Dommages Poussée"
  // damage-panel line (see pushDamageLine) - showing the raw effect too would be redundant.
  const nonDamageEffects = (grade.effects || []).filter(e => !isWeaponEffect(e.label) && e.effectId !== 5);

  const paramsItems = [
    paramIconItem("PA", `${grade.apCost} PA`),
    paramIconItem("Portée", grade.minRange === grade.range ? `Portée ${grade.range}` : `Portée ${grade.minRange}-${grade.range}`),
    plainParamItem(grade.rangeCanBeBoosted ? "Portée modifiable" : "Portée fixe"),
    plainParamItem(grade.castInLine ? "Lancer en ligne" : "Lancer libre"),
    paramIconItem("% Critique", `Critique ${sim.critRate}%`),
  ];
  if (grade.castInDiagonal) paramsItems.push(plainParamItem("Diagonale"));
  if (grade.maxCastPerTurn) {
    // maxCastPerTarget is a separate, per-target cap (e.g. "Toupet": 3 lancers par tour,
    // mais 2 par cible) - shown alongside the per-turn cap only when it's actually set and
    // stricter than it, so a spell with no target-specific limit isn't cluttered with a
    // redundant "(X par cible)" repeating the same number.
    const perTargetText = grade.maxCastPerTarget && grade.maxCastPerTarget < grade.maxCastPerTurn
      ? ` (dont ${grade.maxCastPerTarget} par cible)` : "";
    paramsItems.push(plainParamItem(`${grade.maxCastPerTurn} lancer${grade.maxCastPerTurn > 1 ? "s" : ""} par tour${perTargetText}`));
  } else if (grade.maxCastPerTarget) {
    paramsItems.push(plainParamItem(`${grade.maxCastPerTarget} lancer${grade.maxCastPerTarget > 1 ? "s" : ""} par tour par cible`));
  }
  if (grade.maxStack > 0) paramsItems.push(plainParamItem(`Cumul : ${grade.maxStack}`));

  card.innerHTML = `
    <div class="spell-card-header">
      <span class="spell-card-icon-slot"></span>
      <div class="spell-card-header-text">
        <div class="spell-card-title">${escapeHtml(spell.name + idSuffix(spell.id))}</div>
        <div class="spell-card-level">${locked ? `Débloqué au niveau ${unlockLevel}` : `Niveau ${grade.minPlayerLevel}${spell.obtainLevel !== grade.minPlayerLevel ? ` (débloqué Nv. ${spell.obtainLevel})` : ""}`}</div>
      </div>
      ${gradeTabsHtml(spell, locked ? null : grade)}
    </div>
    ${spell.description || grade.zone ? `<div class="spell-card-top">${spell.description ? `<div class="spell-card-description">${escapeHtml(spell.description)}</div>` : ""}${zoneLineHtml(grade.zone)}</div>` : ""}
    ${damageSectionHtml(sim)}
    <hr class="spell-card-hr">
    <div class="spell-card-params">
      ${paramsItems.join("")}
    </div>
    ${nonDamageEffects.length ? `<hr class="spell-card-hr"><div class="spell-card-effects">${effectsGridHtml(nonDamageEffects)}</div>` : ""}
  `;
  card.querySelector(".spell-card-icon-slot").replaceWith(spellIconEl(spell, "✨", "spell-card-icon"));
  wireDamageToggle(card);
  return card;
}

// ---------- Lignées (two per class) ----------

// data/lignees.json, written by outils/WawaSync from Jondo : for each class its two lineages (name, text, ultimate spell, and "spells" = class spell id ->
// the spell shown in its place while that lineage is chosen). "pending" = the lineages of the class are not defined yet.
let lineagesData = null;
let currentLineageId = null; // lineage shown in the class spells modal (null = the first one)

async function loadLineagesData() {
  if (!lineagesData) lineagesData = await fetch("data/lignees.json", { cache: "no-cache" }).then(r => { if (!r.ok) throw new Error(r.status); return r.json(); });
  return lineagesData;
}

/** A picture of icons/lignees. */
function lineageIconEl(lineage, className) {
  const img = document.createElement("img");
  img.className = className;
  img.src = `icons/lignees/${lineage.id}.png`;
  img.alt = "";
  return img;
}

/** The lineage itself, laid out like a spell : picture, name, what it does. The Bellaphone's ones also give what their Bellaura does to allies and enemies. */
function renderLineageCard(lineage) {
  const card = document.createElement("div");
  card.className = "spell-card";
  card.innerHTML = `
    <div class="spell-card-header">
      <span class="spell-card-icon-slot"></span>
      <div class="spell-card-header-text"><div class="spell-card-title">${escapeHtml(lineage.name)}</div></div>
    </div>
    <div class="spell-card-top"><div class="spell-card-description">${escapeHtml(lineage.description)}</div></div>`;
  card.querySelector(".spell-card-icon-slot").replaceWith(lineageIconEl(lineage, "spell-card-icon lineage-icon"));
  if (lineage.allies || lineage.enemies) {
    const side = (title, cls, effects, texts) => {
      const lines = (effects || []).map(effectLineHtml).concat((texts || []).map(t => specialSpellLineHtml("", t)));
      return lines.length ? `<div><div class="lineage-side-title ${cls}">${title}</div><div class="effects-col">${lines.join("")}</div></div>` : "";
    };
    const sides = side("Alliés", "lineage-side-ally", lineage.allies, lineage.alliesText) + side("Ennemis", "lineage-side-enemy", lineage.enemies, lineage.enemiesText);
    if (sides) card.insertAdjacentHTML("beforeend", `<hr class="spell-card-hr"><div class="lineage-sides">${sides}</div>`);
  }
  return card;
}

/** The « Lignée » frame : the icons of the two lineages, then the chosen one (left) and its ultimate (right). onPick(id) when an icon is clicked. */
function renderLineagePanel(classLineages, chosen, level, onPick) {
  const panel = document.createElement("div");
  panel.className = "lineage-panel";
  const top = document.createElement("div");
  top.className = "lineage-panel-top";
  top.innerHTML = `<span class="lineage-panel-label">Lignée</span>`;
  panel.appendChild(top);
  if (classLineages.pending) {
    top.insertAdjacentHTML("beforeend", `<span class="lineage-pending">À venir</span>`);
    return panel;
  }
  for (const lineage of classLineages.lineages) {
    const btn = document.createElement("button");
    btn.type = "button";
    btn.className = "lineage-btn" + (lineage === chosen ? " active" : "");
    btn.title = lineage.name;
    btn.setAttribute("aria-label", lineage.name);
    btn.setAttribute("aria-pressed", String(lineage === chosen));
    btn.appendChild(lineageIconEl(lineage, ""));
    btn.addEventListener("click", () => { if (lineage !== chosen) onPick(lineage.id); });
    top.appendChild(btn);
  }
  const cards = document.createElement("div");
  cards.className = "lineage-cards";
  cards.appendChild(renderLineageCard(chosen));
  if (chosen.ultimate) cards.appendChild(renderSpellVariantCard(chosen.ultimate, level));
  panel.appendChild(cards);
  return panel;
}

async function openClassSpells(breedId) {
  const breed = BREEDS.find(b => b.id === breedId);
  if (!breed) return;
  currentClassBreedId = breedId;
  const data = await loadLineagesData().catch(e => { console.error("lignees.json", e); return null; });
  if (currentClassBreedId !== breedId) return; // closed, or another class opened, while the file was loading
  document.getElementById("classSpellsModalTitle").textContent = breed.name;
  const body = document.getElementById("classSpellsModalBody");
  body.innerHTML = "";
  const level = getCharLevel();

  // the « Lignée » frame comes first ; the chosen lineage puts its own spells in place of the class's
  const classLineages = data && data.classes[breed.id];
  const lineage = classLineages && (classLineages.lineages.find(l => l.id === currentLineageId) || classLineages.lineages[0]);
  if (classLineages) {
    body.appendChild(renderLineagePanel(classLineages, lineage, level, id => { currentLineageId = id; openClassSpells(breed.id); }));
  }
  const shown = spell => (lineage && lineage.spells[spell.id]) || spell;

  for (const spell of breed.spells) {
    const row = document.createElement("div");
    row.className = "compatible-sets-body";
    row.style.marginBottom = "16px";
    row.appendChild(renderSpellVariantCard(shown(spell), level));
    if (spell.variant) row.appendChild(renderSpellVariantCard(shown(spell.variant), level));
    body.appendChild(row);
  }

  document.getElementById("classSpellsModalOverlay").classList.remove("hidden");
}

function closeClassSpells() {
  document.getElementById("classSpellsModalOverlay").classList.add("hidden");
  currentClassBreedId = null;
}

function renderHiddenModalBody() {
  const body = document.getElementById("hiddenModalBody");
  body.innerHTML = "";

  const entries = hiddenModalMode === "items"
    ? hiddenItemsInCurrentCategory()
    : [...SETS_BY_ID.values()].filter(s => hiddenSetIds.has(s.id));

  if (entries.length === 0) {
    body.innerHTML = '<div class="stat-empty">Rien de caché ici.</div>';
    return;
  }

  for (const entry of entries) {
    const row = document.createElement("div");
    row.className = "set-item-row";
    if (hiddenModalMode === "items") {
      row.appendChild(itemIconEl(entry, "🎒", "item-icon"));
    } else {
      const icon = document.createElement("span");
      icon.className = "item-icon icon-fallback";
      icon.textContent = "📦";
      row.appendChild(icon);
    }
    const name = document.createElement("span");
    name.className = "set-item-name";
    name.textContent = entry.name;
    row.appendChild(name);

    const unhideBtn = document.createElement("button");
    unhideBtn.type = "button";
    unhideBtn.className = "equip-item-btn";
    unhideBtn.textContent = "Démasquer";
    unhideBtn.addEventListener("click", () => {
      if (hiddenModalMode === "items") {
        hiddenItemIds.delete(entry.id);
        saveHidden();
        renderItemList();
      } else {
        hiddenSetIds.delete(entry.id);
        saveHidden();
        renderSetsList();
      }
      updateHiddenButtonsLabel();
      renderHiddenModalBody();
    });
    row.appendChild(unhideBtn);

    body.appendChild(row);
  }
}

function unhideAllInCurrentModal() {
  if (hiddenModalMode === "items") {
    for (const i of hiddenItemsInCurrentCategory()) hiddenItemIds.delete(i.id);
    saveHidden();
    renderItemList();
  } else if (hiddenModalMode === "sets") {
    hiddenSetIds = new Set();
    saveHidden();
    renderSetsList();
  }
  updateHiddenButtonsLabel();
  renderHiddenModalBody();
}

main().catch(err => {
  document.body.innerHTML = `<pre style="color:#d9686b;padding:20px;">Erreur de chargement : ${err.message}\n${err.stack || ""}</pre>`;
  console.error(err);
});
