# Karakter motor – Ugrás másik ablakra

Ez a dokumentum az [akciók](./actions.md) bővítése: a [Screenmate (Karakter)](../../README.md#screenmate-karakter) séta helyett magától átugorhat egy másik elérhető [ablak tetejére (járható felületre)](../../README.md#ablakperem-járható-felület), vagy le a tálcára. Fogalmak: [Szótár](../../README.md#szótár). A fizika: [physics.md](./physics.md). Bekapcsolás és gyakoriság: [„Akciók” fül](../configuration_engine/actions_view.md).

---

## Működés

| Fázis | Animáció (`Jump`) | Mit csinál a karakter |
|---|---|---|
| Guggolás | `Start` (egyszer) | A cél felé fordul, és helyben leguggol |
| Repülés | `Loop` (ismétlődik) | Ívben átrepül a célra |
| Érkezés | `End` (egyszer) | Landol, és feláll; utána tétlenként folytatja |

1. **Döntés:** amikor a karakter sétálni indulna (Idle → Walking), az ugrás a beállított eséllyel (`ChancePercent`) a séta helyett indul. Ha több, sétaindításkor induló akció van (kellékelejtés, ugrás), a konfiguráció sorrendjében az első nyertes indul.
2. **Cél:** az elérhető felületek közül véletlenszerűen választ. Ha nincs ilyen, a szokásos módon sétál ([`JumpAction`](../../src/CharacterEngine/Actions/CharacterActionController.cs)).
3. **Repülés:** az állapotgép végzi (`MovementDirective.JumpTo`). A karakter `Falling` állapotban van, így megfogható, és ha közben eltűnik a cél, a következő felületre esik.
4. **Szünet:** a vége után `Cooldown` ideig (alapból 15 s) nem ugrik újra.

### Elérhető cél

A karakter `w` szélességéhez és `h` magasságához mérve:

- nem az a felület, amelyen áll, és legalább `0,8 · w` széles;
- legfeljebb `2,5 · h`-val van feljebb; lefelé (pl. a tálcára) bármennyit ugrik;
- a landolási pont legfeljebb `4 · w`-re van oldalra.

**Landolási pont:**
- A célon a karakterhez legközelebbi hely, a cél szélétől fél szélességnyire.
- Ha a cél a kiinduló felület alatt van, és átfedi, akkor a kiinduló felület valamelyik széle mögé ugrik, fél szélességnyire. Különben a kiinduló ablak útban lenne.

### Az ív (`MovementStateMachine`)

- Elrugaszkodáskor a pálya csúcsa a kiindulási és a célpont közül a magasabb fölé `JumpClearancePx` (40 px) magasra kerül. A függőleges sebesség a gravitációból adódik, a vízszintes úgy, hogy a repülési idő alatt a cél X-re érjen.
- A lépésenkénti gravitáció miatt a pálya néhány pixellel eltérhet. Ezért ha a karakter a célplatformra érkezik, pontosan a célpontra kerül, és a cél X-en túl sem halad.
- Repülés közben a kiinduló felületre nem eshet vissza, így a róla lefelé ugrás nem az elrugaszkodás helyén ér véget.
- Elrugaszkodáskor az utasítás `Hold` lesz, így landolás után nem ugrik újra; utána az akció dönt.
- Megfogáskor az ugrás megszűnik, elengedés után a szokásos módon esik.

## Mely ablakok számítanak

A járható felületeket az OS motor adja ([platform-javaslat](../os_event_engine/platform_provider_proposal.md)). Ebből
**kimaradnak**:
- a teljes méretű (maximalizált) és a teljes képernyős ablakok;
- a minimalizált ablakok;
- az alkalmazás saját ablakai (az OS Mock View és a konfigurációs ablak).

Ha minden ablak teljes méretű, a karakter csak a tálcát látja, így magától nem ugrik. Kipróbáláshoz legyen egy nem
teljes méretű ablak a képernyőn, legfeljebb 2,5 karaktermagasságnyira a karakter fölött vagy alatta.

## Kipróbálás

Az OS Mock View **Ugrás** gombja azonnal kér egy ugrást (`ICharacterActionTrigger.RequestJump`).
- Az esélyt és a szünetet figyelmen kívül hagyja, és a futó akciót megszakítja.
- Ha nincs elérhető másik felület, a karakter a **saját felületén szökken előre** legfeljebb 2,5 szélességnyit (a nézési irányba, a szélén visszafelé). Így a gomb mindig látható ugrást ad.
- Ha a karakter a levegőben van, legfeljebb 30 másodpercig vár.
- Az eredményt az ablak alján lévő felirat mutatja: a kérés elindult, vagy nem indulhatott el (`ICharacterActionTrigger.LastRequest`). Ugyanez érvényes az unatkozós gombokra is.
- Az akciónak bekapcsolva kell lennie.

Lásd még: [boredom_test_buttons.md](./boredom_test_buttons.md).

## Ugrás az elejtett kagylóért

Ha a karakter a [kagylóelhagyás](./actions.md#kellék-elejtése-propdrop) után más felületre kerül, mint a kagyló, egy ideig szomorkodik. Utána ugyanezzel az ugrással (`MovementDirective.JumpTo`, ugyanazokkal az elérhetőségi feltételekkel: `JumpAction.Reach`) átugrik a kagyló felületére, és felveszi. Ez a kagylóelhagyás része, nem kell hozzá bekapcsolt `Jump` akció.

## Képek

`assets/characters/kagylo/v2/actions`, mind 6 képkocka, 12 képkocka/s:
- `ugras_elo`: két lábról négy lábra ereszkedik, és rugóként összenyomódik;
- `ugras`: megnyúlt test, felfelé néző orr, enyhe ringás;
- `ugras_le`: összenyomódik, majd két lábra áll.

## Alkalmazott minták ([patterns.md](../patterns.md))

| Minta | Hol |
|---|---|
| **Interceptor** | Az akció a `Directive`-vel veszi át a mozgást; az állapotgép a fizikát végzi, az akciókról nem tud. |
| **Strategy** | `JumpAction` a többi futó akció mellett: saját fázissorrend és célválasztás. |
| **Extension Interface** | Az `IDirectableMovement.IsJumping` és az `ICharacterActionTrigger.RequestJump` bővítés; a közös `ICharacterPhysicsModel` és a `MovementState` nem változott (nincs új mozgásállapot, a repülés `Falling`). |
| **Component Configurator** | Esély és szünet a konfigurációból, mentés után újraindítás nélkül. |
| **Active Object** | Az Ugrás gomb csak leadja a kérést, az ugrás a léptető szálán indul. |

## Tesztek

- [`JumpToTests`](../../tests/CharacterEngine.Tests/StateMachine/JumpToTests.cs): várakozás és fordulás, a csúcs magassága, landolás a célpontra, nincs visszaesés a kiinduló felületre, eltűnő cél, megfogás.
- [`JumpActionTests`](../../tests/CharacterEngine.Tests/Actions/JumpActionTests.cs): a fázisok, ugrás felfelé és a tálcára, nincs cél esetén séta, túl keskeny vagy túl távoli cél, véletlen választás, megfogás, sikertelen esély, kért ugrás, szökkenés a saját felületen (előre és a szélén visszafelé), elévült kérés jelzése.
- [`ViewModelTests`](../../tests/OsEventEngine.Tests/ViewModelTests.cs): az Ugrás gomb és a kérés kimenetelének kiírása.

## Egyeztetendő pontok és korlátok

- **Karakter motor felelősei:** új `MovementDirectiveKind.JumpTo` és `IsJumping` az állapotgépben.
- A cél kiválasztásakor nem nézzük, hogy az útvonalon van-e másik ablak: a karakter átrepülhet rajta.
- A felfelé ugrásnál nem tudjuk, hol van a célablak alja, ezért a karakter „átugorhat” az ablak alsó részén.
