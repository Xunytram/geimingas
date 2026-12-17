# Geimingas – žaidimų vertinimo puslapis

## 1. Sprendžiamo uždavinio aprašymas

Žaidėjų nuomonės apie žaidimus yra išsibarsčiusios po skirtingas parduotuves, forumus ir socialinius tinklus, o profesionalios apžvalgos ne visada atspindi paprastų žaidėjų patirtį. Norint išsirinkti naują žaidimą, tenka ieškoti informacijos keliose vietose.

### 1.1. Sistemos paskirtis

**Geimingas** – tai bendruomenės kuriamas žaidimų katalogas, suskirstytas pagal žanrus. Nariai patys papildo katalogą žaidimais ir juos vertina balais nuo 1 iki 10 su rašytiniais atsiliepimais, o kiekvienam žaidimui apskaičiuojamas vidutinis įvertinimas. Administratoriai prižiūri žanrų sąrašą ir moderuoja naudotojų turinį.

Sistemą sudaro dvi dalys: internetinė aplikacija, kuria naudojasi svečiai, nariai ir administratoriai, ir aplikacijų programavimo sąsaja (API), per kurią aplikacija gauna ir keičia duomenis.

Taikomosios srities objektai susieti hierarchiniu ryšiu „vienas su daug“:

**Žanras → Žaidimas → Atsiliepimas**

### 1.2. Funkciniai reikalavimai

**Svečias** (neprisijungęs naudotojas) galės:
1. Peržiūrėti pagrindinį puslapį su geriausiai įvertintais žaidimais ir naujausiais atsiliepimais.
2. Peržiūrėti žanrų sąrašą.
3. Peržiūrėti žanro žaidimų sąrašą, ieškoti ir filtruoti žaidimus (pagal pavadinimą, kūrėją, išleidimo datą, vidutinį įvertinimą).
4. Peržiūrėti žaidimo informaciją, vidutinį įvertinimą ir atsiliepimų sąrašą.
5. Užsiregistruoti ir prisijungti.

**Narys** galės:
1. Atsijungti.
2. Pridėti naują žaidimą pasirinktame žanre.
3. Redaguoti ir šalinti savo pridėtus žaidimus.
4. Parašyti žaidimo atsiliepimą su įvertinimu nuo 1 iki 10 (vienas atsiliepimas vienam žaidimui).
5. Redaguoti ir šalinti savo atsiliepimus.

**Administratorius** galės:
1. Kurti, redaguoti ir šalinti žanrus (žanro, kuriame yra žaidimų, pašalinti negalima).
2. Redaguoti ir šalinti bet kurį žaidimą ar atsiliepimą.

## 2. Sistemos architektūra

Sistemos sudedamosios dalys:

- **Kliento pusė** (angl. *front-end*) – Blazor WebAssembly su MudBlazor komponentais. Programa veikia naršyklėje ir su serveriu bendrauja per REST API (JSON).
- **Serverio pusė** (angl. *back-end*) – ASP.NET Core 10 API. Duomenų bazė – PostgreSQL, prieiga per Entity Framework Core (ORM).

Sistema talpinama Microsoft Azure debesyje. Blazor programos failus ir REST API pateikia tas pats Azure App Service serveris (vienas domenas), todėl nereikia CORS, o atnaujinimo žetono slapukas gali būti `SameSite=Strict`. Duomenys saugomi Azure Database for PostgreSQL serveryje.

![UML diegimo diagrama](docs/diegimo-diagrama.png)

### Pasirinktos technologijos

| Sritis | Technologija | Kodėl |
|---|---|---|
| Serverio dalis | ASP.NET Core 10 (Minimal API), C# | Greita, tipizuota, integruotas JWT ir OpenAPI palaikymas |
| Duomenų prieiga | Entity Framework Core 10 + Npgsql | ORM su migracijomis, parametrizuotos užklausos (apsauga nuo SQL injekcijų) |
| Duomenų bazė | PostgreSQL 17 | Atviro kodo reliacinė DB, palaiko ryšius ir apribojimus, prieinama Azure debesyje |
| Validacija | FluentValidation | Aiškios validacijos taisyklės, klaidos grąžinamos su kodu 422 |
| API dokumentacija | Microsoft.AspNetCore.OpenApi + Scalar | Automatiškai generuojama OpenAPI 3.1 specifikacija ir interaktyvi sąsaja |
| Naudotojo sąsaja | Blazor WebAssembly + MudBlazor | Visa sistema rašoma C#, bendri duomenų modeliai su serveriu, Material Design komponentai |
| Testavimas | xUnit, Testcontainers, Postman | Integraciniai testai su tikra PostgreSQL DB; Postman kolekcija visiems API metodams |
| Debesija | Microsoft Azure (App Service + Azure Database for PostgreSQL) | Pilnas .NET palaikymas, nemokami kreditai studentams |
| Konteineriai | Docker, Docker Compose | Visa sistema paleidžiama viena komanda |

## 3. API sąsaja

Visi metodai pasiekiami adresu `/api`. Duomenys grąžinami JSON formatu, klaidos – [RFC 9457](https://www.rfc-editor.org/rfc/rfc9457) formatu (`application/problem+json`).

OpenAPI specifikacija su užklausų ir atsakymų pavyzdžiais bei galimais atsako kodais: [`docs/openapi.json`](docs/openapi.json) (veikiančioje programoje – `/openapi/v1.json`). Interaktyvi dokumentacija – `/scalar`. Norint išbandyti metodus, kuriems reikia prisijungti: `POST /api/auth/login` → nukopijuokite `accessToken` → *Authentication* skiltyje įklijuokite kaip *Bearer* žetoną.

| # | Metodas | Kelias | Aprašymas | Rolė |
|---|---|---|---|---|
| 1 | `GET` | `/genres` | Žanrų sąrašas | Svečias |
| 2 | `GET` | `/genres/{genreId}` | Žanro informacija | Svečias |
| 3 | `POST` | `/genres` | Sukurti žanrą | Administratorius |
| 4 | `PUT` | `/genres/{genreId}` | Atnaujinti žanrą | Administratorius |
| 5 | `DELETE` | `/genres/{genreId}` | Pašalinti žanrą | Administratorius |
| 6 | `GET` | `/genres/{genreId}/games` | Žanro žaidimų sąrašas | Svečias |
| 7 | `GET` | `/genres/{genreId}/games/{gameId}` | Žaidimo informacija | Svečias |
| 8 | `POST` | `/genres/{genreId}/games` | Pridėti žaidimą | Narys |
| 9 | `PUT` | `/genres/{genreId}/games/{gameId}` | Atnaujinti žaidimą | Savininkas / Administratorius |
| 10 | `DELETE` | `/genres/{genreId}/games/{gameId}` | Pašalinti žaidimą (kartu ir jo atsiliepimus) | Savininkas / Administratorius |
| 11 | `GET` | `/genres/{genreId}/games/{gameId}/reviews` | Žaidimo atsiliepimų sąrašas | Svečias |
| 12 | `GET` | `/genres/{genreId}/games/{gameId}/reviews/{reviewId}` | Atsiliepimas | Svečias |
| 13 | `POST` | `/genres/{genreId}/games/{gameId}/reviews` | Parašyti atsiliepimą | Narys |
| 14 | `PUT` | `/genres/{genreId}/games/{gameId}/reviews/{reviewId}` | Atnaujinti atsiliepimą | Savininkas / Administratorius |
| 15 | `DELETE` | `/genres/{genreId}/games/{gameId}/reviews/{reviewId}` | Pašalinti atsiliepimą | Savininkas / Administratorius |

Papildomi metodai:

| Metodas | Kelias | Aprašymas |
|---|---|---|
| `GET` | `/dashboard` | Pagrindinio puslapio duomenys, sudaryti iš kelių esybių: geriausiai įvertinti žaidimai (su žanru), naujausi atsiliepimai (su žaidimu ir autoriumi), statistika |
| `POST` | `/auth/register`, `/auth/login`, `/auth/refresh`, `/auth/logout` | Registracija, prisijungimas, žetonų atnaujinimas, atsijungimas |
| `GET` | `/auth/me` | Prisijungusio naudotojo informacija |

**Puslapiavimas.** Sąrašų metodai priima `page` (numatyta 1) ir `pageSize` (numatyta 10, daugiausia 50) parametrus ir grąžina:

```json
{
  "items": [ ... ],
  "page": 1,
  "pageSize": 10,
  "totalCount": 23,
  "totalPages": 3,
  "links": [
    { "rel": "self", "href": "/api/genres/1/games?page=1&pageSize=10", "method": "GET" },
    { "rel": "next", "href": "/api/genres/1/games?page=2&pageSize=10", "method": "GET" }
  ]
}
```

**Filtravimas.**
- Žanrai: `search` (pavadinime).
- Žaidimai: `search` (pavadinime), `developer`, `releasedFrom`, `releasedTo`, `minScore`.
- Atsiliepimai: `minScore`, `maxScore`.

**Hipermedija.** Kiekvienas objektas turi `links` sąrašą su nuorodomis į save, tėvinį ir vaikinius resursus. Redagavimo ir šalinimo nuorodos pateikiamos tik tada, kai naudotojas turi teisę atlikti tą veiksmą.

**Atsako kodai**

| Kodas | Kada |
|---|---|
| `200 OK` | Sėkminga užklausa (`GET`, `PUT`) |
| `201 Created` | Sukurtas resursas (`Location` antraštė rodo į naują resursą) |
| `204 No Content` | Pašalintas resursas |
| `400 Bad Request` | Neteisingai suformuota užklausa (pvz., sugadintas JSON, neteisingo tipo parametras) |
| `401 Unauthorized` | Nepateiktas arba negaliojantis žetonas |
| `403 Forbidden` | Naudotojas neturi teisės atlikti veiksmo |
| `404 Not Found` | Resursas nerastas arba nepriklauso nurodytam tėviniam resursui |
| `409 Conflict` | Naudotojas jau įvertino žaidimą; šalinamas žanras dar turi žaidimų; vardas ar el. paštas užimtas |
| `422 Unprocessable Entity` | Duomenys nepraeina validacijos (pvz., įvertinimas 11, tuščias pavadinimas) |

## 4. Autentifikacija ir autorizacija

Naudojami JWT žetonai, pasirašomi HMAC-SHA256 algoritmu:

- **Prieigos žetonas** (access token) galioja 15 min. ir siunčiamas `Authorization: Bearer` antraštėje. Jame saugomas naudotojo ID (`sub`), vardas (`name`) ir rolė (`role`).
- **Atnaujinimo žetonas** (refresh token) galioja 7 d. ir saugomas `HttpOnly`, `Secure`, `SameSite=Strict` slapuke, todėl JavaScript negali jo perskaityti.
- **Žetonų rotacija:** kiekvieną kartą atnaujinant, senas atnaujinimo žetonas atšaukiamas ir išduodamas naujas. Duomenų bazėje saugoma tik žetono maiša (SHA-256).
- **Pakartotinio panaudojimo aptikimas:** jei pateikiamas jau atšauktas žetonas (galimai pavogtas), atšaukiama visa to prisijungimo žetonų grandinė.
- **Atsijungimas** atšaukia naudotojo atnaujinimo žetoną ir ištrina slapuką.

| Rolė | Teisės |
|---|---|
| **Svečias** | Skaityti žanrus, žaidimus, atsiliepimus; registruotis, prisijungti |
| **Narys** | Svečio teisės + pridėti žaidimus, rašyti atsiliepimus, redaguoti ir šalinti **tik savo** žaidimus bei atsiliepimus |
| **Administratorius** | Nario teisės + valdyti žanrus; redaguoti ir šalinti bet kurį žaidimą ar atsiliepimą |

## 5. Naudotojo sąsaja

Sąsaja sukurta su Blazor WebAssembly ir MudBlazor (`src/Geimingas.Client`). Ją pateikia tas pats serveris kaip ir API.

| Puslapis | Adresas | Turinys |
|---|---|---|
| Pradžia | `/` | Statistika, geriausiai įvertinti žaidimai, naujausi atsiliepimai (`GET /api/dashboard`) |
| Žanrai | `/zanrai` | Žanrų sąrašas su paieška ir puslapiavimu; administratoriui – kūrimas, redagavimas, šalinimas |
| Žanras | `/zanrai/{id}` | Žanro žaidimai su filtrais (pavadinimas, kūrėjas, išleidimo datos, mažiausias įvertinimas) |
| Žaidimas | `/zanrai/{id}/zaidimai/{id}` | Žaidimo informacija ir atsiliepimai su įvertinimo filtru |
| Prisijungimas, registracija | `/prisijungti`, `/registracija` | Paskyros formos |

- Kūrimo, redagavimo ir šalinimo formos atidaromos modaliniuose languose (`Dialogs/`).
- Redagavimo ir šalinimo mygtukai rodomi tik tada, kai API atsakyme yra `update` / `delete` nuorodos.
- Prieigos žetonas laikomas tik atmintyje. Perkrovus puslapį sesija atkuriama iš atnaujinimo žetono slapuko, o pasibaigus prieigos žetonui jis atnaujinamas automatiškai (`Services/AuthHeaderHandler.cs`).
- Spalvų paletė ir šriftai: `AppTheme.cs` ir `wwwroot/css/app.css`. Šriftas *Exo 2* (SIL OFL licencija) talpinamas pačiame projekte (`wwwroot/fonts`).
- Lūžio taškas – 768 px: siauresniame ekrane horizontalus meniu pakeičiamas „hamburger“ meniu.

Sąsajos wireframe'ai (šaltinis – [`docs/wireframes.drawio`](docs/wireframes.drawio)):

![Pradžios puslapis](docs/pradzia.drawio.png)
![Žanro žaidimų sąrašas](docs/zanro-zaidimai.drawio.png)
![Žaidimo puslapis su atsiliepimo langu](docs/atsiliepimai.drawio.png)
![Mobilus vaizdas](docs/mobilus.drawio.png)

## 6. Paleidimas

Reikalinga: [.NET 10 SDK](https://dotnet.microsoft.com/download) ir [Docker Desktop](https://www.docker.com/products/docker-desktop/).

**Visa sistema Docker konteineriuose:**

```sh
docker compose up --build
```

Programa: http://localhost:5080, API dokumentacija: http://localhost:5080/scalar. Prievadą galima pakeisti kintamuoju `GEIMINGAS_PORT`.

Tuščia duomenų bazė paleidimo metu užpildoma demonstraciniais duomenimis (6 žanrai, 23 žaidimai, 35 atsiliepimai). Demonstracinės paskyros (slaptažodis visoms – `Geimingas123!`, keičiamas nustatymu `Seed:DemoPassword`):

| Naudotojas | Rolė |
|---|---|
| `admin` | Administratorius |
| `tomas`, `egle`, `lukas`, `ieva`, `marius` | Narys |

Norint iš naujo užpildyti DB: `docker compose down -v` ir vėl `docker compose up --build`.

**Kūrimo režimu** (DB konteineryje, API ir Blazor per `dotnet`):

```sh
docker compose up -d db
dotnet run --project src/Geimingas.Api
```

Programa: http://localhost:5038.

**Integraciniai testai** (reikia veikiančio Docker):

```sh
dotnet test
```

**Postman kolekcija** [`postman/Geimingas.postman_collection.json`](postman/Geimingas.postman_collection.json) – 49 užklausos, apimančios visus API metodus ir klaidų atvejus (400, 401, 403, 404, 409, 422), su testais. Postman programoje: *Import* → *Run collection*. Arba komandine eilute (reikia Node.js):

```sh
npx newman run postman/Geimingas.postman_collection.json
```

Kolekcija sukuria savo duomenis ir pabaigoje juos pašalina, todėl ją galima leisti pakartotinai. Adresą keičia kolekcijos kintamasis `baseUrl` (numatyta `http://localhost:5080`).

### Projekto struktūra

```
src/Geimingas.Api/         REST API, DB modelis ir migracijos, Blazor failų pateikimas
src/Geimingas.Client/      Blazor WebAssembly naudotojo sąsaja
src/Geimingas.Contracts/   Bendri užklausų ir atsakymų modeliai (API ir Client)
tests/Geimingas.Api.Tests/ Integraciniai testai
```
