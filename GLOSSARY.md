# Beyond The Blight: Russian glossary (binding for every chunk)

Game: a roguelite dungeon crawler. The hero's health is spent on actions (attacking, walking, mining,
lockpicking); "invincibility" in code = health. Tone: short, punchy game UI; informal "ты"-less
imperatives for buttons ("Играть", "Закрыть"), no "Вы".

## Fixed terms (use exactly these, inflect as needed)

| English | Russian |
|---|---|
| Beyond The Blight (game title) | Beyond The Blight (never translate) |
| Blight (the corruption; stage.shard "BLIGHT") | Скверна / СКВЕРНА |
| shard(s) (currency dropped by elites, spent on gem pulls) | осколок / осколки |
| Shatter (breaking into pieces; NOT shards) | Дробление (урон от дробления) |
| gem (socketed into the sword) | самоцвет |
| gem pull | призыв самоцвета (pull = призыв) |
| socket / socketed gem | гнездо / вставленный самоцвет |
| gem energy (socket energy budget) | энергия самоцветов |
| gem power | сила самоцветов |
| coins / crystals / ore | монеты / кристаллы / руда |
| mining / mine | добыча / добывать |
| health, HP | здоровье, ОЗ |
| DMG (short label) | УРН |
| damage | урон |
| crit, critical hit / overcrit | крит, критический удар / сверхкрит |
| Armor (= lower health cost for the player's own action) | Выносливость (Travel Armor = Выносливость в пути; Attack Armor = Выносливость в бою; Mining Armor = Выносливость при добыче; Lockpick Armor = Выносливость при взломе; Boss Armor = Выносливость против босса) |
| lockpick | взлом (замка), отмычка |
| master key | мастер-ключ |
| chain lightning | цепная молния |
| weak point / weakness | слабое место |
| auto attack / auto walk / auto pickup | автоатака / автоходьба / автосбор |
| room / corridor / boss corridor | комната / коридор / коридор босса |
| chest / shop / event / combat | сундук / лавка / событие / бой |
| elite (enemy) | элитный враг, элита |
| boss | босс |
| checkpoint | контрольная точка |
| Sanctuary | Святилище |
| run (one attempt) | забег |
| Reawaken / Reawakening / Reawakened (prestige reset) | Возрождение / возродиться / Возрождённый |
| Awaken Hero | Пробуждение героя |
| revive / second wind | воскрешение / второе дыхание |
| Echoes | Отголоски |
| Bargain | Сделка |
| relic / Reliquary | реликвия / Реликварий |
| skill / skill web | навык / паутина навыков |
| companion, pet | спутник |
| cat / bat / gecko / squid / orb | кот / летучая мышь / геккон / кальмар / сфера |
| Berserk | Берсерк |
| dice / dungeon dice | кости / кости подземелья |
| vault / altar / curse | хранилище / алтарь / проклятие |
| momentum / streak / lucky | натиск / серия / удачный |
| backpack / inventory / equipment / loot | рюкзак / инвентарь / снаряжение / добыча (loot title: «Трофеи») |
| blacksmith | кузнец |
| cooldown / duration / chance | перезарядка / длительность / шанс |
| level (upgrade level) | уровень |
| Common / Uncommon / Rare / Epic / Legendary / Mythic | Обычный / Необычный / Редкий / Эпический / Легендарный / Мифический |

## Proper names

Biomes (stage.*, rendered UPPERCASE): FOREST = ЛЕС; LAVA = ЛАВА; GRAVEYARD (ossuary) = КЛАДБИЩЕ;
Ossuary (band name in notes/headers) = Оссуарий; FROST (rime) = МОРОЗ; Rime = Изморозь;
ROSEGLASS HOLLOW = ЛОЩИНА СТЕКЛЯННЫХ РОЗ; DROWNED BELFRY = ЗАТОПЛЕННАЯ ЗВОННИЦА;
Biome names must fit the «Новые земли» banner: at most ~180 font units (ЛОЩИНА СТЕКЛЯННЫХ РОЗ = 177), no Й or Ё.
INKBOUND ARCHIVE = АРХИВ ЧЕРНИЛ (not ЧЕРНИЛЬНЫЙ: the breve of Й hits the «Новые земли» line above the biome name).

Bosses: First Interred = Первый Погребённый; Bloomwarden = Страж Цветения;
Knell Cantor = Певчий Похоронного Звона; Blotted Codex = Запятнанный Кодекс.

Weapons: Woody = Деревяшка; Steely = Стальнушка; Excalibur = Экскалибур; Durendal = Дюрандаль;
Neon = Неон; Void = Пустота; Graveglass = Могильное Стекло; Starless = Беззвёздный;
Rimefang = Клык Изморози; Winterheart = Сердце Зимы; Prismshard = Призменный Осколок;
Tidebreaker = Волнолом; Inkfang = Чернильный Клык; Blightbreaker = Сокрушитель Скверны.

Gems: Ruby = Рубин; Topaz = Топаз; Amethyst = Аметист; Diamond = Алмаз; Bloodstone = Гелиотроп;
Garnet = Гранат. Empty socket = Пустое гнездо.

## Hard rules

1. Keep every placeholder and markup exactly: `{0}`, `{1:0.##}`, `{0:N0}`, `<br>`, `<sprite name=...>`,
   `<color=...>`, `<b>`, literal `\n` sequences, `%`, `x`. Same count, same tokens. You may reorder
   them when Russian word order needs it.
2. Numbers in descriptions are literal text: keep them exactly.
3. Read each row's Notes: they say where the text is shown, size limits, whether it is uppercased,
   and which translations must match. Russian runs ~20-30% longer than English, so when a note gives
   a box width, prefer the shorter natural wording (abbreviations like «ур.», «шт.» are fine).
4. Rows whose note says the pixel font draws A-Z only (e.g. ui.unlock.ticker): keep the English word.
5. If the English cell is empty, leave the Russian empty. If the English is pure markup/placeholders
   (e.g. `<sprite name=coins>{0}`), copy it unchanged.
6. Use «ё» where it belongs. Use Russian quotes «». Use the dash «—» with spaces.
7. Grammatical gender: rarity labels describe a «самоцвет»/«предмет» (masculine) unless the note says
   otherwise.
