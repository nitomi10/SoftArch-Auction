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

![Use Case][figures/use_case.png]

### Leírás

Egy aukcióra és az aukció életciklusát a következő tulajdonságok jellemzik:

- Egy felhasználó (a továbbiakban: *eladó*) **kiír** egy *aukciót*, melynek során megadja az *aukció adatait*.
  - *kikiáltási ár*: forintban meghatározott ár, melynél alacsonyabb licit nem elfogadható
  - *licitnövekmény*: forintban meghatározott minimum összeg, amennyivel a a legutóbbi licitösszegnél (annak híján a kikiáltási árnál) nagyobb licitet kell adnia a következő licitet tevő vásárlónak
  - *név*: az eladni kívánt tárgy neve
  - *leírás*: szabadszöveges leírás
  <!-- - *címkék*: már meglévő vagy újonnan létrehozott, a tárgy jellegét, kategóriáját leíró  címkék listája (maximum 5) -->
  - *képek*: PNG formátumú képfájlok (max. 5 MB méretű)
  - *aukció kezdete*: pontos dátum és idő, mely előtt az aukcióra licit nem tehető
  - *aukció vége*: pontos dátum és idő, mely után az aukcióra licit nem tehető
- A kiírás során az eladó opcionálisan használhat **mesterséges intelligencia alapú feldolgozást**, mely a feltöltött kép alapján beállítja a tárgy nevét és rövid leírását, amennyiben azok még nincsenek kitöltve.
- A kiírást követően az aukció azonnal megjelenik a nyilvántartásban böngészhető aukciók között.
- Az eladó az aukció adatait **módosíthatja** a kiírást követően.
- Az aukció kezdetét követően az aukció adatai nem módosíthatók.
- Az eladó az aukciót háromféleképpen **törölheti**:
  - az aukció kezdete előtt törléssel, mely esetben azonnal eltávolítja a rendszer az aukciót a nyilvántartásból;
  - az aukció kezdete után idő előtti megszüntetéssel, mely esetben az aukció eredménytelenül zárul, több licitet nem tehetnek vásárlók az aukcióra, a rendszer pedig feloldja a legutóbb licitet tevő vásárló egyenlegén a zárolt összeget;
  - az aukció kezdete után idő előtti lezárással, mely esetben


- Aukciók keresése, szűrése, amely magában foglalja:

  - Aukciók keresése adataik alapján (szabadszavas keresés az összes metaadat alapján)

  - aukciók listájának megjelenítése címkéik alapján

    - egy megadott címkével ellátott aukciók listázása

    - megadott címkék mindegyikével ellátott aukciók listázása („és kapcsolat”)

    - megadott címkék valamelyikével ellátott aukciók listázása („vagy kapcsolat”)

    - bizonyos metaadat alapján megadott ár és/vagy idő tartományba eső aukciók listázása (pl. a 10000-50000 Ft közti aukciós árral rendelkező aukciók megjelenítése)

  - új, a keresési feltételeknek megfelelő aukciók automatikus megjelenítése

- Aukcióra való licitálás amely magában foglalja:

  - licit növelése egy megadott új árra

  - licit növelése minimális értékkel

  - automata licitáló beállítása (mekkora ugrásokkal, mekkora összegig)

  - licitálási idő rövid idővel való meghosszabítása abban az esetben, ha az aukció vége előtt röviden próbál valaki licitálni (eladó által állítható paraméterekkel (hányszor, végleges idő, stb.)

- Aukció archiválása a program adatbázisában lezárása után, nyertestől pénz levonása, eladó kifizetése.

## Technikai paraméterek 

Az alkalmazás háromrétegű architektúrát követ.
A backend szerver **ASP.NET Core** alapokon nyugszik, a webes frontend pedig **React.js** technológiára épül, modern komponenskönyvtárakat felhasználva.
A webes platform melletti döntés a kompatibilitás és a fejlesztés gyorsasága okán született, mivel így a felhasználók bármelyik, népszerű böngészőn keresztül elérhetik az alkalmazást a használt operációs rendszertől függetlenül.
Az alkalmazás a strukturált adatait egy *relációs adatbázis-kezelő rendszerben (RDBMS)* tárolja, melyhez **PostgreSQL** adatbázis backendet használ.
Az adatbázist a backend egy *object-relational mapper (ORM)* rendszeren keresztül éri el, melyhez az **Entity Framework (EF) Core**-ra támaszkodik.
A backend a felhasználók regisztrációjához és bejelentkeztetéshez szükséges hitelesítési infrastruktúrát, illetőleg a kapcsolódó adatmodelleket az **ASP.NET Core Identity**-re építve valósítja meg.
Az alkalmazás aukciók élő frissítését a .NET **Server-Sent Svents** API-t használva végzi.
A backend mesterséges intelligencia funkciókhoz a **`Microsoft.Extensions.AI`** könyvtárra épít.
A rendszer kialakítása támogatja, hogy az ipari sztenderdeknek megfelelően, bármelyik felhőplatformon, **GNU/Linux** (pl. Debian 13, Ubuntu Server 26.04, Red Hat Enterprise Linux 10.2) vagy Windows Server alapú on-prem infrastruktúrán könnyen üzemeltethető legyen. Továbbá telepítési modellként a **Docker** vagy **Kubernetes** alapú konténerizációs technológiákat is elsőosztályú célplatformként támogatja.

<!--
Kérdések

- Milyen fajta aukciók (Angol, Holland, Zárt Nyílt) egy elég  
- Egy, logikus, loherens szabalyok  
- .     Üzleti szabályok, unit testelni, mock, coverage, integracios teszt, ha vaj ido (backend, db, no ui), e2e (ui is)  
- Figyelőlista  
- AI címkézés, allapot felmerese ai-jal, kep alapjan, leiras
- Automatikus licit (Max, increment)  
- Minimális licitlépcső (változhat-e, )  
- Minimál ár, Reserve price (Ha nem megy el min-ért kidobja ilyen startal)  
- Kell fedezet a licithez? Honnan „töltődik fel”?  Balance
- Licit history? (név nélkül) igen  
- User mit tud? Moderátor kell-e? Nem szukseges (nice to have)
-->