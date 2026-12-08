## Konfigurációs motor – Karakterek

Több [karakter](../../README.md#screenmate-karakter) (pl. Mangó, Kagyló) is tárolható, egyszerre egy aktív. Egy karakterhez a saját [mozgásállapotainak](../../README.md#mozgásállapot-alapállapot) animációi és a saját [akciói](../character_engine/actions.md) tartoznak. A [viselkedési szabályok](../../README.md#viselkedési-szabály) overlay-ei közösek, mert [rendszereseményekhez](../../README.md#rendszeresemény--metrika-os-check) kötődnek, nem a karakterhez. Fogalmak: [Szótár](../../README.md#szótár). A séma többi része: [schema.md](./schema.md), az akcióké: [actions_schema.md](./actions_schema.md).

---

### Mappaszerkezet

Minden szállított kép karakterenként van bontva az `assets/characters/<karakter>` alatt:

```
assets/characters/<karakter>/
  idle/  walking/  falling/  dragging/   mozgásállapotok (kötelező)
  actions/<fázismappa>/                  akciók fázisai (ha vannak)
  overlays/<név>/                        a karakterhez rajzolt overlay-képek (forrásként)
  christmas/                             karácsonyi képek (ha vannak)
assets/christmas/                        közös: a sapka és a pózkatalógus
```

| Karakter | Mappa |
|---|---|
| Mangó (alapkarakter) | [`assets/characters/mango`](../../assets/characters/mango) (korábban `assets/movement` és `assets/overlays`) |
| Kagyló | [`assets/characters/kagylo`](../../assets/characters/kagylo) (korábban `assets/characters/kagylo/v2`) |
| Kagyló v1 | [`assets/characters/kagylo_v1`](../../assets/characters/kagylo_v1) (korábban `assets/characters/kagylo/v1`) |

---

### Karakter mappából

A konfigurációs ablak **Karakter → Karakter mappából…** gombjával elég a karakter mappáját kiválasztani. A program az egységes nevű almappákat magától megtalálja ([`CharacterFolderImport`](../../src/ConfigurationEngine/Model/CharacterFolderImport.cs)):

| Almappa | Mi lesz belőle |
|---|---|
| `idle`, `walking`, `falling`, `dragging` | A négy mozgásállapot. **Mind a négy kötelező**, és kell bennük kép, különben a felvétel nem történik meg (a hiba megmondja, mi hiányzik). |
| `actions/<név>` a Kagylónál használt nevekkel | Akciófázisok, pl. `elejt` → kellékelejtés `Drop`, `medence_elo` → medence `Start`, `ugras` → ugrás `Loop`. A teljes lista: [kagylo.md](./kagylo.md#akciók-képei-actions). |
| `actions/<fajta>/<fázis>` (általános alak) | Bármelyik akció, a fajta és a fázis angol nevével, kisbetűvel, pl. `actions/pool/start`, `actions/jump/loop`. |
| `overlays/<név>` | Animációs forrás (a szabályokhoz kiválasztható); a szabályok nem cserélődnek. |

- Egy akció csak akkor jön létre, ha a fajtájának **minden** fázisa megvan ([actions_schema.md](./actions_schema.md#characteractionanimation)). Az akciók a szállított alapértékekkel (esély, szünet, időtartam) és **kikapcsolva** jönnek létre; az Akciók fülön kapcsolhatók be.
- Ami kimaradt (ismeretlen mappa, hiányos akció), azt a fül üzenete felsorolja.
- **Útvonalak:** ha a mappa az alkalmazás `assets` mappájában van, vagy egy olyan `assets` mappában (pl. a repóban), amelynek ugyanaz a képe az alkalmazásban is megvan, a forrás **relatív** útvonalat kap ([`PortablePaths`](../../src/ConfigurationEngine/Media/PortablePaths.cs)). Így ugyanaz a beállítás az exe-ből és a forrásból futtatva is működik. Más mappánál a teljes útvonal tárolódik.
- A már meglévő, azonos útvonalú forrásokat újrahasznosítja, ezért ugyanaz a mappa kétszer felvéve sem duplázza a forrásokat. A karakter neve a mappa neve, foglalt névnél sorszámmal.

### Konfigurációs ablak

A **Karakter** fül tetején a karakterek listája, az aktív mellett „(aktív)”:

- **Aktívvá tesz:** mentés után ennek a karakternek a mozgása és akciói futnak (újraindítás nélkül).
- **Karakter mappából…:** lásd fent.
- **Új karakter:** a kiválasztott karakter mozgási animációinak másolatával; a forrásai alább cserélhetők.
- **Törlés:** a kiválasztott, nem aktív karakter, a mozgási animációival és akcióival együtt. A forrásai megmaradnak (a Források fülön törölhetők). Az utolsó karakter nem törölhető.
- **Név:** szerkeszthető, kötelező és egyedi.

Alatta a méret (közös), majd **a kiválasztott karakter** négy mozgásállapota. Az **Akciók** fülön egy „Karakter” oszlop mutatja, melyik akció melyik karakteré; csak az aktív karakter akciói futnak. A Források fül „Használja” oszlopa a karaktert is mutatja (pl. `Kagyló: Idle`).

---

### Séma

```mermaid
erDiagram
    Character ||--|{ MovementAnimation : "mozgása"
    Character ||--o{ CharacterAction : "akciói"
    Character ||--o{ CharacterSettings : "aktív"
    Character {
        int Id PK
        text Name "1–64, egyedi"
        text Folder "tájékoztató, lehet üres"
    }
    MovementAnimation {
        int CharacterId PK, FK
        text MovementState PK
        int AnimationSourceId FK
        real FramesPerSecond
    }
```

- [`Character`](../../src/ConfigurationEngine/Model/Character.cs): legalább egy kell. Új, még nem mentett karakternél negatív ideiglenes azonosító ([Ideiglenes azonosítók](./implementation.md#ideiglenes-azonosítók)).
- `MovementAnimation`: kulcsa mostantól `(CharacterId, MovementState)`; **minden karakternek mind a négy** mozgásállapot kell. A hiba kulcsa `"<karakter>:<állapot>"`, pl. `"2:Idle"`.
- `CharacterSettings.ActiveCharacterId`: létező karakter (alapból Mangó, 1).
- `CharacterAction.CharacterId`: létező karakter.
- Törlés: a karakter a mozgási animációit és akcióit is törli (`CASCADE`); az aktív karakter nem törölhető (`RESTRICT`).
- Betöltéskor a hibás karakter a mozgásával és akcióival együtt kimarad (legalább Mangó mindig marad), a hiányzó mozgásállapot a szállított alapanimációt kapja, a nem létező aktív karakter helyett az első lesz aktív.
- A futó konfiguráció ([`AnimationSetBuilder`](../../src/ConfigurationEngine/Runtime/AnimationSetBuilder.cs)) csak az aktív karakter mozgását és akcióit építi fel. Az `IConfigurationService` és az `ICharacterActionProvider` szerződése nem változott.

### Migráció

Az `AddCharacters` és a `SeedCharacterMovements` migráció a meglévő adatbázist adatvesztés nélkül alakítja át:

1. Létrejön a három szállított karakter: Mangó (1), Kagyló (2), Kagyló v1 (3).
2. A meglévő mozgási animációk az 1-es karakterhez kerülnek (változatlanul), a meglévő akciók Kagylóhoz.
3. Az útvonalak **csak a régi előtagot** cserélik (`movement/` → `characters/mango/`, `overlays/` → `characters/mango/overlays/`, `characters/kagylo/v2/` → `characters/kagylo/`, `characters/kagylo/v1/` → `characters/kagylo_v1/`), a teljes (pl. repóból tallózott) útvonalakban is. A felhasználó által átírt útvonalak így is az új helyre mutatnak. A „Kagyló v2 – ” kezdetű nevek „Kagyló – ”-ra rövidülnek.
4. Kagyló és Kagyló v1 megkapja a saját mozgási animációit (ha a forrásuk megvan).
5. **Ha Mangó mozgása a vidra képeire mutat** (az „Alap – …” forrásokat a vidrára állították át, ahogy ezen az ágon az exe és a tesztindító adatbázisában), akkor valójában a vidrát használták: Kagyló lesz az aktív karakter (így az akciói tovább futnak), és az „Alap – …” források visszakapják Mangó képeit.

Az EF Core SQLite-on a táblaátépítést (az új elsődleges kulcsot) a migráció végére halasztja, ezért kerültek a 4–5. lépés beszúrásai külön migrációba. Tesztek: [`CharacterMigrationTests`](../../tests/ConfigurationEngine.Tests/CharacterMigrationTests.cs).

---

### Alkalmazott minták ([patterns.md](../patterns.md))

- **Component Configurator:** a karakter adatként érkezik, az aktív karakter mentés után újraindítás nélkül cserélődik.
- **Extension Interface:** a Karakter motor felé a meglévő szerződések nem változtak; a futó konfiguráció adja az aktív karakter animációit.
- **Wrapper Facade:** a mappa beolvasása (`CharacterFolderImport`) és az útvonalak hordozhatóvá tétele (`PortablePaths`) elrejti a fájlrendszert a nézetmodell elől.

### Tesztek

- [`CharacterFolderImportTests`](../../tests/ConfigurationEngine.Tests/CharacterFolderImportTests.cs): a szállított Kagyló-mappa (újrahasznosított források, öt akció, öt overlay), assets-en kívüli mappa az általános akcióalakkal, hiányzó mozgásállapot, kétszeri felvétel, mentés valódi azonosítókkal, törlés, validálás.
- [`CharactersOnCharacterTabTests`](../../tests/ConfigurationEngine.Tests/View/CharactersOnCharacterTabTests.cs): lista, felvétel mappából, új karakter, átnevezés, aktívvá tétel, mentés, törlés, kiválasztás.
- [`CharacterMigrationTests`](../../tests/ConfigurationEngine.Tests/CharacterMigrationTests.cs): a meglévő adatbázis átalakítása.

### Egyeztetendő

- **Konfigurációs motor felelősei:** új tábla, módosított kulcs (`MovementAnimation`), Mangó képeinek új helye. A [schema.md](./schema.md), a [default_overlays.md](./default_overlays.md) és a [media.md](./media.md) útvonalait az áthelyezés miatt frissítettük; a sémaleírásuk kiegészítése ezzel a dokumentummal még hátravan.
- **Karakter motor felelősei:** a karácsonyi mód és a tálcaikon a karakterenkénti mappákból olvas.
