# Követelményspecifikáció
*Online aukció rendszer készítése - Szoftverarchitektúrák tárgy házi feladat*

## Rövid feladatkiírás

Az elkészítendő szoftver egy webalkalmazás, amely képes online valósidejű aukciók véghezvitelére (aukciók kiírására, listázására, módosítására, törlésére, lezárására, aukciókon való licitálásra stb.).

Az aukciók és a felhasználók tevékenységének moderálása nem képezi jelen projekt témáját. Az elkészítendő szoftver célja az nagy mennyiségű aukció online lebonyolításának biztosítása sok dokumentum esetén. Bővebb leírás a feladatleírás részben olvasható.

## A fejlesztői csapat
A csapat tagjai:

| csapattag neve  | Neptun-kód  | E-mail cím  |
| :---- | :---- | :---- |
| Niethammer Tamás | UXLVRE  | niethammer.tomi@gmail.com  |
| Szatmáry Zoltán |  AIO6BZ | szatmary.zoltan@edu.bme.hu |
| Szabó Gergő István | YBKOCW | szabo.gergoistvan@edu.bme.hu |
| Szijártó Marcal | KEUGC6 | szijarto.marcal@edu.bme.hu |

A csapatban dedikált szerepek kiosztását a csapat kis mérete miatt nem tartottuk fontosnak.

## Részletes feladatleírás

A projekt során célunk egy olyan webalkalmazás készítése, amely képes *Angol árverés* típusú, online aukciók egységes weboldalon történő kezelésére. A felhasználók bejelentkezés után képesek az aukciók kezelésére, hozzájuk tartozó licitek és saját aukcióik tárolására.


### Use Case Diagram

A feladatkiírásban írtak szemléltetésére az alábbiakban látható use case diagram szolgál segítségül.

![Use Case](figures/use_case.png)

### Leírás

A rendszerben a felhasználót a következő tulajdonságok jellemzik:

- Egy felhasználó **regisztrálhat** a rendszerbe, mely során megadja az *adatait*.
  - *név*: a felhasználó teljes neve
  - *e-mail cím*: a felhasználó azonosítását szolgáló, egyedi e-mail cím
  - *jelszó*: a felhasználó azonosítását szolgáló jelszó
  <!-- TODO: eldönteni, hogy ezen a ponton kell-e többet írni, pl. ha OAuth2-t szeretnénk használni -->
- Egy felhasználó **bejelentkezhet** a rendszerbe, mely során megadja az *azonosító adatait*.
- Egy felhasználó **kijelentkezhet** a rendszerből, mely során a rendszer megszünteti a felhasználó azonosítását.
- Egy felhasználó **megtekintheti** a saját adatait, mely során a rendszer megjeleníti az *adatait*.
- Egy felhasználó **módosíthatja** a saját adatait, mely során megváltoztathatja az *adatait*.
- Egy felhasználó **törölheti** a saját fiókját, mely során a rendszer megszünteti a felhasználó azonosítását és törli a felhasználó adatait.
  - A felhasználó nem törölheti a fiókját, ha az aukciókban licitet tett, és az aukciók még nem zárultak le.
  - Törlés esetén a felhasználó által kiírt aukciók az aukció kezdete előtt törlésre kerülnek, az aukció kezdete után pedig az aukció eredménytelenül zárul, a legutóbbi licitet tevő vásárló egyenlegén a rendszer feloldja a zárolt összeget.
- Egy felhasználó **feltöltheti** a saját egyenlegét, mely során a rendszer a felhasználó egyenlegét növeli a feltöltött összeggel.
- Egy felhasználó **kiutalhatja** a saját egyenlegét, mely során a rendszer a felhasználó egyenlegét csökkenti a kiutalt összeggel.

A rendszerben az aukciót a következő tulajdonságok jellemzik:

- Egy felhasználó (a továbbiakban: *eladó*) **kiírhat** egy *aukciót*, melynek során megadja az *aukció adatait*.
  - *kikiáltási ár*: forintban meghatározott ár, melynél alacsonyabb licit nem elfogadható
  - *licitlépcső*: forintban meghatározott minimum összeg, amennyivel a a legutóbbi licitösszegnél (annak híján a kikiáltási árnál) nagyobb licitet kell adnia a következő licitet tevő vásárlónak
  - *név*: az eladni kívánt tárgy neve
  - *leírás*: szabadszöveges leírás
  <!-- - *címkék*: már meglévő vagy újonnan létrehozott, a tárgy jellegét, kategóriáját leíró  címkék listája (maximum 5) -->
  - *képek*: PNG formátumú képfájlok (max. 5 MB méretű)
  - *aukció kezdete*: pontos dátum és idő, mely előtt az aukcióra licit nem tehető
  - *aukció vége*: pontos dátum és idő, mely után az aukcióra licit nem tehető
- A kiírás során az eladó opcionálisan használhat **mesterséges intelligencia alapú feldolgozást**, mely a feltöltött kép alapján beállítja a tárgy nevét és rövid leírását, amennyiben azok még nincsenek kitöltve.
- A kiírást követően az aukció azonnal **megjelenik** a nyilvántartásban böngészhető aukciók között.
- Az eladó az aukció adatait **módosíthatja** a kiírást követően.
- Az aukció kezdetét követően az aukció adatai nem módosíthatók.
- Az eladó az aukciót háromféleképpen **törölheti**:
  - Az aukció kezdete előtt törléssel, mely esetben azonnal eltávolítja a rendszer az aukciót a nyilvántartásból.
  - Az aukció kezdete után idő előtti megszüntetéssel, mely esetben az aukció eredménytelenül zárul, több licitet nem tehetnek vásárlók az aukcióra, a rendszer pedig feloldja a legutóbb licitet tevő vásárló egyenlegén a zárolt összeget.
  - Az aukció kezdete után idő előtti lezárással, mely esetben a legutóbbi licitet tevő vásárló **nyeri** az aukciót, ha volt ilyen, különben eredménytelenül zárul az aukció.
- Egy aukció *aktív* egy adott időpillanatban, ha az adott időpillanatban az aukció kezdete már elmúlt, az aukció vége pedig még nem következett be, továbbá az aukciót nem törölte az eladó.

- Egy felhasználó a kiírt aukciók listájában, nyilvántartásában **élőben nyomonkövetheti** és **böngészheti** az aukciókat, amely magában foglalja:
  - aukciók **keresését** azok adatai alapján (szabadszavas keresés az aukciók bármely adata alapján);
  - aukciók **szűrését**:
    - címkéik alapján:
      - egy megadott címkével ellátott
      - több megadott címke mindegyikével ellátott ("ÉS kapcsolat”)
      - több megadott címke valamelyikével ellátott ("VAGY kapcsolat”)
    - ártartomány alapján
    - időtartomány alapján
  - új, a keresési feltételeknek megfelelő aukciók **automatikus megjelenítését**.

- Egy felhasználó (a továbbiakban: *vásárló*) **licitálhat**, azaz *licitet* tehet egy aukcióra egy meghatározott *licitösszegben*, amennyiben teljesülnek a következő feltételek
  - az aukció *aktív*,
  - a *licitösszeg* nagyobb vagy egyenlő az aukcióra a legutóbbi licittételnél megadott licitösszeg és az aukcióhoz meghatározott *licitlépcső* összegénél
  - és a vásárló *egyenlege* biztosít fedezetet a *licithez*, azaz nagyobb vagy egyenlő az *egyenleg* a *licitösszeg* és a tranzakció után a platformnak fizetendő *jutalék* együttes összegénél.
- Sikeres licitálás esetén a rendszer zárolja a vásárló egyenlegéből a licitösszeget és a jutalékot, ezzel egy időben pedig az aukcióra legutóbb licitet tevő vásárló zárolását a rendszer **feloldja**, a zárolt összeget **visszatéríti**.

- **Sikerrel zárul** egy aukció, ha volt licitet tevő vásárló, és az aukció az aukció végét elérte vagy idő előtt lezárult.
  - A sikeres zárást követően a legutóbbi licitet tevő vásárló a *nyertes*.
  - Zárás után a rendszer a nyertestől levonja az egyenlegéről a legutóbbi licitelése során zárolt összeget és a jutalékot, az eladó egyenlegére pedig jóváírja a vásárló licitösszegét.
- **Eredménytelenül zárul** egy aukció, ha az aukció az aukció végét elérte vagy idő előtt lezárult, és nem volt licitet tevő vásárló, vagy az aukció az eladó által kezdeményezett, idő előtti megszüntetéssel ért véget.

## Technikai paraméterek 

Az alkalmazás háromrétegű architektúrát követ.
A backend szerver **ASP.NET Core** alapokon nyugszik, a webes frontend pedig **React.js** technológiára épül, modern komponenskönyvtárakat felhasználva.
A webes platform melletti döntés a kompatibilitás és a fejlesztés gyorsasága okán született, mivel így a felhasználók bármelyik, népszerű böngészőn keresztül elérhetik az alkalmazást a használt operációs rendszertől függetlenül.
Az alkalmazás a strukturált adatait egy *relációs adatbázis-kezelő rendszerben (RDBMS)* tárolja, melyhez **PostgreSQL** adatbázis backendet használ.
Az adatbázist a backend egy *object-relational mapper (ORM)* rendszeren keresztül éri el, melyhez az **Entity Framework (EF) Core**-ra támaszkodik.
A backend a felhasználók regisztrációjához és bejelentkeztetéshez szükséges hitelesítési infrastruktúrát, illetőleg a kapcsolódó adatmodelleket az **ASP.NET Core Identity**-re építve valósítja meg.
Az alkalmazás aukciók élő frissítését a .NET **Server-Sent Events** API-t használva végzi.
A backend mesterséges intelligencia funkciókhoz a **`Microsoft.Extensions.AI`** könyvtárra épít.
A rendszer kialakítása támogatja, hogy az ipari sztenderdeknek megfelelően, bármelyik felhőplatformon, **GNU/Linux** (pl. Debian 13, Ubuntu Server 26.04, Red Hat Enterprise Linux 10.2) vagy Windows Server alapú on-prem infrastruktúrán könnyen üzemeltethető legyen. Továbbá telepítési modellként a **Docker** vagy **Kubernetes** alapú konténerizációs technológiákat is elsőosztályú célplatformként támogatja.

<!--
Kérdések

- Elég egy fajta aukciót támogatni: legyenek, logikus, koherens szabalyok.
  - Üzleti szabályok kellenek, legyen minimális unit tesztelés mockolt függőségekkel.
  - Opcionális: coverage
  - Opcionális: ha marad idő, integrációs teszt (backend, db, no ui), end-to-end (backend, db, ui) teszt.
- Opcionális: figyelőlista
- Név nélküli licit history
-->
