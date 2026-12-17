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

Sistema talpinama Microsoft Azure debesyje. Blazor programos failus ir REST API pateikia tas pats Azure App Service serveris (vienas domenas), todėl nereikia CORS, o atnaujinimo žetono slapukas gali būti `SameSite=Strict`. Duomenys saugomi Azure Database for PostgreSQL serveryje. Diegimas automatizuotas su GitHub Actions: po kiekvieno pakeitimo `master` šakoje projektas sukompiliuojamas, paleidžiami testai ir programa įdiegiama į Azure App Service (`.github/workflows/master_geimingas.yml`).

![UML diegimo diagrama](docs/diegimo-diagrama.png)

### 2.1. Pasirinktos technologijos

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

## 3. Naudotojo sąsajos projektas

Sąsaja sukurta su Blazor WebAssembly ir MudBlazor (`src/Geimingas.Client`). Ją pateikia tas pats serveris kaip ir API. Prieš kuriant sąsają draw.io įrankiu nubraižyti langų wireframe'ai (šaltinis – [`docs/wireframes.drawio`](docs/wireframes.drawio)). Žemiau prie kiekvieno wireframe'o pateikta jį atitinkančio realizuoto lango iškarpa.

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

### 3.1. Pradžios puslapis

Wireframe:

![Pradžios puslapio wireframe](docs/pradzia.drawio.png)

Realizacija:

![Pradžios puslapis](docs/ui/pradzia.jpg)

### 3.2. Žanro žaidimų sąrašas

Wireframe:

![Žanro žaidimų sąrašo wireframe](docs/zanro-zaidimai.drawio.png)

Realizacija:

![Žanro žaidimų sąrašas](docs/ui/zanro-zaidimai.jpg)

Į šį puslapį patenkama iš žanrų sąrašo (administratoriui rodomi redagavimo ir šalinimo mygtukai):

![Žanrų sąrašas](docs/ui/zanrai.jpg)

### 3.3. Žaidimo puslapis ir atsiliepimo langas

Wireframe:

![Žaidimo puslapio ir atsiliepimo lango wireframe](docs/atsiliepimai.drawio.png)

Realizacija:

![Žaidimo puslapis](docs/ui/zaidimas.jpg)

![Atsiliepimo rašymo langas](docs/ui/atsiliepimo-langas.jpg)

### 3.4. Mobilus vaizdas (< 768 px)

Wireframe:

![Mobilaus vaizdo wireframe](docs/mobilus.drawio.png)

Realizacija (kairėje – žanro puslapis, dešinėje – atidarytas „hamburger“ meniu):

![Mobilus vaizdas](docs/ui/mobilus.png)

## 4. API specifikacija

Visi metodai pasiekiami adresu `/api`. Duomenys grąžinami JSON formatu, klaidos – [RFC 9457](https://www.rfc-editor.org/rfc/rfc9457) formatu (`application/problem+json`).

OpenAPI 3.1 specifikacija su užklausų ir atsakymų pavyzdžiais bei galimais atsako kodais: [`docs/api-spec.yaml`](docs/api-spec.yaml). Ji generuojama iš kodo; veikiančioje programoje pasiekiama adresais `/openapi/v1.yaml` ir `/openapi/v1.json`. Interaktyvi dokumentacija – `/scalar`. Norint išbandyti metodus, kuriems reikia prisijungti: `POST /api/auth/login` → nukopijuokite `accessToken` → *Authentication* skiltyje įklijuokite kaip *Bearer* žetoną.

### 4.1. Metodų sąrašas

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

### 4.2. Puslapiavimas, filtravimas ir hipermedija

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

### 4.3. Autentifikacija ir autorizacija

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

### 4.4. Atsako kodai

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

### 4.5. Metodų atsako kodai ir panaudojimo pavyzdžiai

Kiekvienam metodui nurodyti galimi atsako kodai (pagal OpenAPI specifikaciją) ir tikra užklausa su atsakymu, gauta iš veikiančios sistemos su demonstraciniais duomenimis. Žetonai ir slapukų reikšmės sutrumpinti (`…`). Pavyzdys atsiveria paspaudus „Pavyzdys“.

#### Autentifikacija

##### `POST /api/auth/register` – Registracija

Atsako kodai:

- `201` – resursas sukurtas, `Location` rodo į jį
- `400` – neteisingai suformuota užklausa (sugadintas JSON, neteisingo tipo parametras)
- `409` – toks naudotojo vardas ar el. paštas jau užimtas
- `422` – duomenys nepraeina validacijos

<details><summary>Pavyzdys</summary>

Užklausa:

```http
POST /api/auth/register HTTP/1.1
Content-Type: application/json

{
  "userName": "naujokas",
  "email": "naujokas@example.com",
  "password": "Slaptazodis123!"
}
```

Atsakymas:

```http
HTTP/1.1 201 Created
Location: /api/auth/me
Set-Cookie: geimingas_refresh=…; path=/api/auth; secure; samesite=strict; httponly
Content-Type: application/json

{
  "accessToken": "eyJhbGciOiJIUzI1NiIs…",
  "accessTokenExpiresAt": "2026-12-17T19:11:39.7697597+00:00",
  "user": {
    "id": 13,
    "userName": "naujokas",
    "email": "naujokas@example.com",
    "role": "Member"
  }
}
```

</details>

##### `POST /api/auth/login` – Prisijungimas

Atsako kodai:

- `200` – sėkmė
- `400` – neteisingai suformuota užklausa (sugadintas JSON, neteisingo tipo parametras)
- `401` – neteisingas naudotojo vardas arba slaptažodis
- `422` – duomenys nepraeina validacijos

<details><summary>Pavyzdys</summary>

Užklausa:

```http
POST /api/auth/login HTTP/1.1
Content-Type: application/json

{
  "userName": "tomas",
  "password": "Geimingas123!"
}
```

Atsakymas:

```http
HTTP/1.1 200 OK
Set-Cookie: geimingas_refresh=…; path=/api/auth; secure; samesite=strict; httponly
Content-Type: application/json

{
  "accessToken": "eyJhbGciOiJIUzI1NiIs…",
  "accessTokenExpiresAt": "2026-12-17T19:11:39.9097632+00:00",
  "user": {
    "id": 2,
    "userName": "tomas",
    "email": "tomas@geimingas.lt",
    "role": "Member"
  }
}
```

</details>

##### `POST /api/auth/refresh` – Atnaujinti žetonus

Atsako kodai:

- `200` – sėkmė
- `401` – nėra slapuko arba atnaujinimo žetonas negalioja (pakartotinai panaudotas žetonas atšaukia visą grandinę)

<details><summary>Pavyzdys</summary>

Užklausa:

```http
POST /api/auth/refresh HTTP/1.1
Cookie: geimingas_refresh=…
```

Atsakymas:

```http
HTTP/1.1 200 OK
Set-Cookie: geimingas_refresh=…; path=/api/auth; secure; samesite=strict; httponly
Content-Type: application/json

{
  "accessToken": "eyJhbGciOiJIUzI1NiIs…",
  "accessTokenExpiresAt": "2026-12-17T19:11:40.2614758+00:00",
  "user": {
    "id": 2,
    "userName": "tomas",
    "email": "tomas@geimingas.lt",
    "role": "Member"
  }
}
```

</details>

##### `POST /api/auth/logout` – Atsijungimas

Atsako kodai:

- `204` – atnaujinimo žetonas atšauktas, slapukas ištrintas

<details><summary>Pavyzdys</summary>

Užklausa:

```http
POST /api/auth/logout HTTP/1.1
Cookie: geimingas_refresh=…
```

Atsakymas:

```http
HTTP/1.1 204 No Content
Set-Cookie: geimingas_refresh=…; path=/api/auth; secure; samesite=strict; httponly
```

</details>

##### `GET /api/auth/me` – Prisijungęs naudotojas

Atsako kodai:

- `200` – sėkmė
- `401` – nepateiktas arba negaliojantis prieigos žetonas
- `404` – žetone nurodytas naudotojas nebeegzistuoja

<details><summary>Pavyzdys</summary>

Užklausa:

```http
GET /api/auth/me HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIs…
```

Atsakymas:

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "id": 2,
  "userName": "tomas",
  "email": "tomas@geimingas.lt",
  "role": "Member"
}
```

</details>

#### Žanrai

##### `GET /api/genres` – Žanrų sąrašas

Atsako kodai:

- `200` – sėkmė
- `400` – neteisingai suformuota užklausa (sugadintas JSON, neteisingo tipo parametras)

<details><summary>Pavyzdys</summary>

Užklausa:

```http
GET /api/genres?pageSize=2 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIs…
```

Atsakymas:

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "items": [
    {
      "id": 5,
      "name": "Lenktynės",
      "description": "Automobilių lenktynės – nuo arkadinių iki realistinių simuliatorių.",
      "gameCount": 3,
      "createdAt": "2026-07-31T21:36:49.595483+00:00",
      "links": [
        { "rel": "self", "href": "/api/genres/5", "method": "GET" },
        { "rel": "games", "href": "/api/genres/5/games", "method": "GET" },
        { "rel": "update", "href": "/api/genres/5", "method": "PUT" },
        { "rel": "delete", "href": "/api/genres/5", "method": "DELETE" }
      ]
    },
    {
      "id": 6,
      "name": "Nepriklausomi žaidimai",
      "description": "Mažų studijų kuriami originalūs žaidimai su savitu stiliumi.",
      "gameCount": 4,
      "createdAt": "2026-07-31T21:36:49.595483+00:00",
      "links": [
        { "rel": "self", "href": "/api/genres/6", "method": "GET" },
        { "rel": "games", "href": "/api/genres/6/games", "method": "GET" },
        { "rel": "update", "href": "/api/genres/6", "method": "PUT" },
        { "rel": "delete", "href": "/api/genres/6", "method": "DELETE" }
      ]
    }
  ],
  "page": 1,
  "pageSize": 2,
  "totalCount": 6,
  "totalPages": 3,
  "links": [
    { "rel": "self", "href": "/api/genres?pageSize=2&page=1", "method": "GET" },
    { "rel": "next", "href": "/api/genres?pageSize=2&page=2", "method": "GET" }
  ]
}
```

</details>

##### `GET /api/genres/{genreId}` – Žanro informacija

Atsako kodai:

- `200` – sėkmė
- `404` – žanras nerastas

<details><summary>Pavyzdys</summary>

Užklausa:

```http
GET /api/genres/4 HTTP/1.1
```

Atsakymas:

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "id": 4,
  "name": "Šaudyklės",
  "description": "Pirmojo ar trečiojo asmens šaudymo žaidimai, kuriuose svarbi reakcija ir taktika.",
  "gameCount": 3,
  "createdAt": "2026-07-31T21:36:49.595483+00:00",
  "links": [
    { "rel": "self", "href": "/api/genres/4", "method": "GET" },
    { "rel": "games", "href": "/api/genres/4/games", "method": "GET" }
  ]
}
```

</details>

##### `POST /api/genres` – Sukurti žanrą

Atsako kodai:

- `201` – resursas sukurtas, `Location` rodo į jį
- `400` – neteisingai suformuota užklausa (sugadintas JSON, neteisingo tipo parametras)
- `401` – nepateiktas arba negaliojantis prieigos žetonas
- `403` – tik administratorius
- `409` – toks žanras jau yra
- `422` – duomenys nepraeina validacijos

<details><summary>Pavyzdys</summary>

Užklausa:

```http
POST /api/genres HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIs…
Content-Type: application/json

{
  "name": "Galvosūkiai",
  "description": "Loginiai ir erdviniai galvosūkiai."
}
```

Atsakymas:

```http
HTTP/1.1 201 Created
Location: /api/genres/14
Content-Type: application/json

{
  "id": 14,
  "name": "Galvosūkiai",
  "description": "Loginiai ir erdviniai galvosūkiai.",
  "gameCount": 0,
  "createdAt": "2026-12-17T18:56:40.6136175+00:00",
  "links": [
    { "rel": "self", "href": "/api/genres/14", "method": "GET" },
    { "rel": "games", "href": "/api/genres/14/games", "method": "GET" },
    { "rel": "update", "href": "/api/genres/14", "method": "PUT" },
    { "rel": "delete", "href": "/api/genres/14", "method": "DELETE" }
  ]
}
```

</details>

##### `PUT /api/genres/{genreId}` – Atnaujinti žanrą

Atsako kodai:

- `200` – sėkmė
- `400` – neteisingai suformuota užklausa (sugadintas JSON, neteisingo tipo parametras)
- `401` – nepateiktas arba negaliojantis prieigos žetonas
- `403` – tik administratorius
- `404` – žanras nerastas
- `409` – toks žanras jau yra
- `422` – duomenys nepraeina validacijos

<details><summary>Pavyzdys</summary>

Užklausa:

```http
PUT /api/genres/14 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIs…
Content-Type: application/json

{
  "name": "Galvosūkiai",
  "description": "Loginiai, erdviniai ir fizikos galvosūkiai."
}
```

Atsakymas:

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "id": 14,
  "name": "Galvosūkiai",
  "description": "Loginiai, erdviniai ir fizikos galvosūkiai.",
  "gameCount": 0,
  "createdAt": "2026-12-17T18:56:40.613617+00:00",
  "links": [
    { "rel": "self", "href": "/api/genres/14", "method": "GET" },
    { "rel": "games", "href": "/api/genres/14/games", "method": "GET" },
    { "rel": "update", "href": "/api/genres/14", "method": "PUT" },
    { "rel": "delete", "href": "/api/genres/14", "method": "DELETE" }
  ]
}
```

</details>

##### `DELETE /api/genres/{genreId}` – Pašalinti žanrą

Atsako kodai:

- `204` – pašalinta, atsakymas be turinio
- `401` – nepateiktas arba negaliojantis prieigos žetonas
- `403` – tik administratorius
- `404` – žanras nerastas
- `409` – žanre dar yra žaidimų

<details><summary>Pavyzdys</summary>

Užklausa:

```http
DELETE /api/genres/14 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIs…
```

Atsakymas:

```http
HTTP/1.1 204 No Content
```

</details>

#### Žaidimai

##### `GET /api/genres/{genreId}/games` – Žanro žaidimų sąrašas

Atsako kodai:

- `200` – sėkmė
- `400` – neteisingai suformuota užklausa (sugadintas JSON, neteisingo tipo parametras)
- `404` – žanras arba žaidimas nerastas, arba žaidimas nepriklauso žanrui

<details><summary>Pavyzdys</summary>

Užklausa:

```http
GET /api/genres/4/games?pageSize=2&minScore=8 HTTP/1.1
```

Atsakymas:

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "items": [
    {
      "id": 14,
      "genreId": 4,
      "title": "DOOM Eternal",
      "description": "Greito tempo šaudyklė, kurioje Doom Slayer kovoja su pragaro demonais.",
      "developer": "id Software",
      "releaseDate": "2020-03-20",
      "coverImageUrl": "https://cdn.cloudflare.steamstatic.com/steam/apps/782330/header.jpg",
      "averageScore": 8.5,
      "reviewCount": 2,
      "createdById": 2,
      "createdBy": "tomas",
      "createdAt": "2026-08-23T21:36:49.595483+00:00",
      "updatedAt": null,
      "links": [
        { "rel": "self", "href": "/api/genres/4/games/14", "method": "GET" },
        { "rel": "genre", "href": "/api/genres/4", "method": "GET" },
        { "rel": "reviews", "href": "/api/genres/4/games/14/reviews", "method": "GET" }
      ]
    },
    {
      "id": 16,
      "genreId": 4,
      "title": "Half-Life 2",
      "description": "Gordonas Freemanas kovoja su Kombinatu distopiniame City 17 mieste.",
      "developer": "Valve",
      "releaseDate": "2004-11-16",
      "coverImageUrl": "https://cdn.cloudflare.steamstatic.com/steam/apps/220/header.jpg",
      "averageScore": 10,
      "reviewCount": 1,
      "createdById": 4,
      "createdBy": "lukas",
      "createdAt": "2026-08-25T21:36:49.595483+00:00",
      "updatedAt": null,
      "links": [
        { "rel": "self", "href": "/api/genres/4/games/16", "method": "GET" },
        { "rel": "genre", "href": "/api/genres/4", "method": "GET" },
        { "rel": "reviews", "href": "/api/genres/4/games/16/reviews", "method": "GET" }
      ]
    }
  ],
  "page": 1,
  "pageSize": 2,
  "totalCount": 2,
  "totalPages": 1,
  "links": [
    { "rel": "self", "href": "/api/genres/4/games?pageSize=2&minScore=8&page=1", "method": "GET" }
  ]
}
```

</details>

##### `GET /api/genres/{genreId}/games/{gameId}` – Žaidimo informacija

Atsako kodai:

- `200` – sėkmė
- `404` – žanras arba žaidimas nerastas, arba žaidimas nepriklauso žanrui

<details><summary>Pavyzdys</summary>

Užklausa:

```http
GET /api/genres/4/games/16 HTTP/1.1
```

Atsakymas:

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "id": 16,
  "genreId": 4,
  "title": "Half-Life 2",
  "description": "Gordonas Freemanas kovoja su Kombinatu distopiniame City 17 mieste.",
  "developer": "Valve",
  "releaseDate": "2004-11-16",
  "coverImageUrl": "https://cdn.cloudflare.steamstatic.com/steam/apps/220/header.jpg",
  "averageScore": 10,
  "reviewCount": 1,
  "createdById": 4,
  "createdBy": "lukas",
  "createdAt": "2026-08-25T21:36:49.595483+00:00",
  "updatedAt": null,
  "links": [
    { "rel": "self", "href": "/api/genres/4/games/16", "method": "GET" },
    { "rel": "genre", "href": "/api/genres/4", "method": "GET" },
    { "rel": "reviews", "href": "/api/genres/4/games/16/reviews", "method": "GET" }
  ]
}
```

</details>

##### `POST /api/genres/{genreId}/games` – Pridėti žaidimą

Atsako kodai:

- `201` – resursas sukurtas, `Location` rodo į jį
- `400` – neteisingai suformuota užklausa (sugadintas JSON, neteisingo tipo parametras)
- `401` – nepateiktas arba negaliojantis prieigos žetonas
- `404` – žanras arba žaidimas nerastas, arba žaidimas nepriklauso žanrui
- `422` – duomenys nepraeina validacijos

<details><summary>Pavyzdys</summary>

Užklausa:

```http
POST /api/genres/14/games HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIs…
Content-Type: application/json

{
  "title": "Portal 2",
  "description": "Galvosūkiai su portalų ginklu.",
  "developer": "Valve",
  "releaseDate": "2011-04-19",
  "coverImageUrl": null
}
```

Atsakymas:

```http
HTTP/1.1 201 Created
Location: /api/genres/14/games/31
Content-Type: application/json

{
  "id": 31,
  "genreId": 14,
  "title": "Portal 2",
  "description": "Galvosūkiai su portalų ginklu.",
  "developer": "Valve",
  "releaseDate": "2011-04-19",
  "coverImageUrl": null,
  "averageScore": null,
  "reviewCount": 0,
  "createdById": 2,
  "createdBy": "tomas",
  "createdAt": "2026-12-17T18:56:40.8352962+00:00",
  "updatedAt": null,
  "links": [
    { "rel": "self", "href": "/api/genres/14/games/31", "method": "GET" },
    { "rel": "genre", "href": "/api/genres/14", "method": "GET" },
    { "rel": "reviews", "href": "/api/genres/14/games/31/reviews", "method": "GET" },
    { "rel": "update", "href": "/api/genres/14/games/31", "method": "PUT" },
    { "rel": "delete", "href": "/api/genres/14/games/31", "method": "DELETE" }
  ]
}
```

</details>

##### `PUT /api/genres/{genreId}/games/{gameId}` – Atnaujinti žaidimą

Atsako kodai:

- `200` – sėkmė
- `400` – neteisingai suformuota užklausa (sugadintas JSON, neteisingo tipo parametras)
- `401` – nepateiktas arba negaliojantis prieigos žetonas
- `403` – galima tik savininkui arba administratoriui
- `404` – žanras arba žaidimas nerastas, arba žaidimas nepriklauso žanrui
- `422` – duomenys nepraeina validacijos

<details><summary>Pavyzdys</summary>

Užklausa:

```http
PUT /api/genres/14/games/31 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIs…
Content-Type: application/json

{
  "title": "Portal 2",
  "description": "Bendradarbiavimo ir vieno žaidėjo galvosūkiai su portalų ginklu.",
  "developer": "Valve",
  "releaseDate": "2011-04-19",
  "coverImageUrl": null
}
```

Atsakymas:

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "id": 31,
  "genreId": 14,
  "title": "Portal 2",
  "description": "Bendradarbiavimo ir vieno žaidėjo galvosūkiai su portalų ginklu.",
  "developer": "Valve",
  "releaseDate": "2011-04-19",
  "coverImageUrl": null,
  "averageScore": null,
  "reviewCount": 0,
  "createdById": 2,
  "createdBy": "tomas",
  "createdAt": "2026-12-17T18:56:40.835296+00:00",
  "updatedAt": "2026-12-17T18:56:40.8958802+00:00",
  "links": [
    { "rel": "self", "href": "/api/genres/14/games/31", "method": "GET" },
    { "rel": "genre", "href": "/api/genres/14", "method": "GET" },
    { "rel": "reviews", "href": "/api/genres/14/games/31/reviews", "method": "GET" },
    { "rel": "update", "href": "/api/genres/14/games/31", "method": "PUT" },
    { "rel": "delete", "href": "/api/genres/14/games/31", "method": "DELETE" }
  ]
}
```

</details>

##### `DELETE /api/genres/{genreId}/games/{gameId}` – Pašalinti žaidimą

Atsako kodai:

- `204` – pašalinta, atsakymas be turinio
- `401` – nepateiktas arba negaliojantis prieigos žetonas
- `403` – galima tik savininkui arba administratoriui
- `404` – žanras arba žaidimas nerastas, arba žaidimas nepriklauso žanrui

<details><summary>Pavyzdys</summary>

Užklausa:

```http
DELETE /api/genres/14/games/31 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIs…
```

Atsakymas:

```http
HTTP/1.1 204 No Content
```

</details>

#### Atsiliepimai

##### `GET /api/genres/{genreId}/games/{gameId}/reviews` – Žaidimo atsiliepimų sąrašas

Atsako kodai:

- `200` – sėkmė
- `400` – neteisingai suformuota užklausa (sugadintas JSON, neteisingo tipo parametras)
- `404` – žanras, žaidimas ar atsiliepimas nerastas, arba vaikinis resursas nepriklauso tėviniam

<details><summary>Pavyzdys</summary>

Užklausa:

```http
GET /api/genres/4/games/15/reviews?minScore=7 HTTP/1.1
```

Atsakymas:

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "items": [
    {
      "id": 4,
      "gameId": 15,
      "score": 7,
      "title": "Klasika naujame variklyje",
      "body": "Atrodo geriau nei anksčiau, bet serverių našumas dar ne visada stabilus.",
      "authorId": 2,
      "author": "tomas",
      "createdAt": "2026-10-28T19:36:49.595483+00:00",
      "updatedAt": null,
      "links": [
        { "rel": "self", "href": "/api/genres/4/games/15/reviews/4", "method": "GET" },
        { "rel": "game", "href": "/api/genres/4/games/15", "method": "GET" }
      ]
    },
    {
      "id": 30,
      "gameId": 15,
      "score": 8,
      "title": "Vis dar geriausias komandinis šaudyklis",
      "body": "Taktika ir komandinis darbas čia svarbesni nei reakcija.",
      "authorId": 6,
      "author": "marius",
      "createdAt": "2026-10-13T02:36:49.595483+00:00",
      "updatedAt": null,
      "links": [
        { "rel": "self", "href": "/api/genres/4/games/15/reviews/30", "method": "GET" },
        { "rel": "game", "href": "/api/genres/4/games/15", "method": "GET" }
      ]
    }
  ],
  "page": 1,
  "pageSize": 10,
  "totalCount": 2,
  "totalPages": 1,
  "links": [
    { "rel": "self", "href": "/api/genres/4/games/15/reviews?minScore=7&page=1&pageSize=10", "method": "GET" }
  ]
}
```

</details>

##### `GET /api/genres/{genreId}/games/{gameId}/reviews/{reviewId}` – Atsiliepimas

Atsako kodai:

- `200` – sėkmė
- `404` – žanras, žaidimas ar atsiliepimas nerastas, arba vaikinis resursas nepriklauso tėviniam

<details><summary>Pavyzdys</summary>

Užklausa:

```http
GET /api/genres/4/games/15/reviews/4 HTTP/1.1
```

Atsakymas:

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "id": 4,
  "gameId": 15,
  "score": 7,
  "title": "Klasika naujame variklyje",
  "body": "Atrodo geriau nei anksčiau, bet serverių našumas dar ne visada stabilus.",
  "authorId": 2,
  "author": "tomas",
  "createdAt": "2026-10-28T19:36:49.595483+00:00",
  "updatedAt": null,
  "links": [
    { "rel": "self", "href": "/api/genres/4/games/15/reviews/4", "method": "GET" },
    { "rel": "game", "href": "/api/genres/4/games/15", "method": "GET" }
  ]
}
```

</details>

##### `POST /api/genres/{genreId}/games/{gameId}/reviews` – Parašyti atsiliepimą

Atsako kodai:

- `201` – resursas sukurtas, `Location` rodo į jį
- `400` – neteisingai suformuota užklausa (sugadintas JSON, neteisingo tipo parametras)
- `401` – nepateiktas arba negaliojantis prieigos žetonas
- `404` – žanras, žaidimas ar atsiliepimas nerastas, arba vaikinis resursas nepriklauso tėviniam
- `409` – naudotojas jau įvertino šį žaidimą
- `422` – duomenys nepraeina validacijos

<details><summary>Pavyzdys</summary>

Užklausa:

```http
POST /api/genres/14/games/31/reviews HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIs…
Content-Type: application/json

{
  "score": 9,
  "title": "Protingas ir juokingas",
  "body": "Galvosūkiai sudėtingėja tolygiai."
}
```

Atsakymas:

```http
HTTP/1.1 201 Created
Location: /api/genres/14/games/31/reviews/43
Content-Type: application/json

{
  "id": 43,
  "gameId": 31,
  "score": 9,
  "title": "Protingas ir juokingas",
  "body": "Galvosūkiai sudėtingėja tolygiai.",
  "authorId": 2,
  "author": "tomas",
  "createdAt": "2026-12-17T18:56:41.1559106+00:00",
  "updatedAt": null,
  "links": [
    { "rel": "self", "href": "/api/genres/14/games/31/reviews/43", "method": "GET" },
    { "rel": "game", "href": "/api/genres/14/games/31", "method": "GET" },
    { "rel": "update", "href": "/api/genres/14/games/31/reviews/43", "method": "PUT" },
    { "rel": "delete", "href": "/api/genres/14/games/31/reviews/43", "method": "DELETE" }
  ]
}
```

</details>

##### `PUT /api/genres/{genreId}/games/{gameId}/reviews/{reviewId}` – Atnaujinti atsiliepimą

Atsako kodai:

- `200` – sėkmė
- `400` – neteisingai suformuota užklausa (sugadintas JSON, neteisingo tipo parametras)
- `401` – nepateiktas arba negaliojantis prieigos žetonas
- `403` – galima tik savininkui arba administratoriui
- `404` – žanras, žaidimas ar atsiliepimas nerastas, arba vaikinis resursas nepriklauso tėviniam
- `422` – duomenys nepraeina validacijos

<details><summary>Pavyzdys</summary>

Užklausa:

```http
PUT /api/genres/14/games/31/reviews/43 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIs…
Content-Type: application/json

{
  "score": 10,
  "title": "Protingas ir juokingas",
  "body": "Galvosūkiai sudėtingėja tolygiai, o humoras nepabosta."
}
```

Atsakymas:

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "id": 43,
  "gameId": 31,
  "score": 10,
  "title": "Protingas ir juokingas",
  "body": "Galvosūkiai sudėtingėja tolygiai, o humoras nepabosta.",
  "authorId": 2,
  "author": "tomas",
  "createdAt": "2026-12-17T18:56:41.15591+00:00",
  "updatedAt": "2026-12-17T18:56:41.2647009+00:00",
  "links": [
    { "rel": "self", "href": "/api/genres/14/games/31/reviews/43", "method": "GET" },
    { "rel": "game", "href": "/api/genres/14/games/31", "method": "GET" },
    { "rel": "update", "href": "/api/genres/14/games/31/reviews/43", "method": "PUT" },
    { "rel": "delete", "href": "/api/genres/14/games/31/reviews/43", "method": "DELETE" }
  ]
}
```

</details>

##### `DELETE /api/genres/{genreId}/games/{gameId}/reviews/{reviewId}` – Pašalinti atsiliepimą

Atsako kodai:

- `204` – pašalinta, atsakymas be turinio
- `401` – nepateiktas arba negaliojantis prieigos žetonas
- `403` – galima tik savininkui arba administratoriui
- `404` – žanras, žaidimas ar atsiliepimas nerastas, arba vaikinis resursas nepriklauso tėviniam

<details><summary>Pavyzdys</summary>

Užklausa:

```http
DELETE /api/genres/14/games/31/reviews/43 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIs…
```

Atsakymas:

```http
HTTP/1.1 204 No Content
```

</details>

#### Pagrindinis puslapis

##### `GET /api/dashboard` – Pagrindinio puslapio duomenys

Atsako kodai:

- `200` – sėkmė

<details><summary>Pavyzdys</summary>

Užklausa:

```http
GET /api/dashboard HTTP/1.1
```

Atsakymas (masyvai sutrumpinti iki vieno elemento):

```http
HTTP/1.1 200 OK
Content-Type: application/json

{
  "stats": {
    "genreCount": 6,
    "gameCount": 23,
    "reviewCount": 35,
    "userCount": 13
  },
  "topRatedGames": [
    {
      "id": 16,
      "genreId": 4,
      "genreName": "Šaudyklės",
      "title": "Half-Life 2",
      "coverImageUrl": "https://cdn.cloudflare.steamstatic.com/steam/apps/220/header.jpg",
      "averageScore": 10,
      "reviewCount": 1,
      "links": [
        { "rel": "self", "href": "/api/genres/4/games/16", "method": "GET" }
      ]
    }
  ],
  "latestReviews": [
    {
      "id": 20,
      "genreId": 3,
      "gameId": 10,
      "gameTitle": "Red Dead Redemption 2",
      "author": "lukas",
      "score": 9,
      "title": "Lėtas, bet nepakartojamas",
      "createdAt": "2026-10-29T08:36:49.595483+00:00",
      "links": [
        { "rel": "self", "href": "/api/genres/3/games/10/reviews/20", "method": "GET" },
        { "rel": "game", "href": "/api/genres/3/games/10", "method": "GET" }
      ]
    }
  ],
  "links": [
    { "rel": "self", "href": "/api/dashboard", "method": "GET" }
  ]
}
```

</details>

#### Klaidų pavyzdžiai

<details><summary>400 – Sugadintas JSON</summary>

Užklausa:

```http
POST /api/genres HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIs…
Content-Type: application/json

{"name": "Galvos
```

Atsakymas:

```http
HTTP/1.1 400 Bad Request
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "Bad Request",
  "status": 400,
  "traceId": "00-c31ce0d17ec835d2fcd68e901e57fa47-ce6fc18dcaaa467b-00"
}
```

</details>

<details><summary>401 – Žanro kūrimas be žetono</summary>

Užklausa:

```http
POST /api/genres HTTP/1.1
Content-Type: application/json

{
  "name": "Platformeriai"
}
```

Atsakymas:

```http
HTTP/1.1 401 Unauthorized
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.2",
  "title": "Unauthorized",
  "status": 401,
  "traceId": "00-14e0081cf87a2e74cc0ef614953ec070-7f25d61e78680db8-00"
}
```

</details>

<details><summary>403 – Narys bando pašalinti kito nario žaidimą</summary>

Užklausa:

```http
DELETE /api/genres/4/games/16 HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIs…
```

Atsakymas:

```http
HTTP/1.1 403 Forbidden
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.4",
  "title": "Forbidden",
  "status": 403,
  "detail": "Šalinti galite tik savo pridėtus žaidimus.",
  "traceId": "00-923c1418803184fad83df5ffa32ce5ae-1e39730241859934-00"
}
```

</details>

<details><summary>404 – Žaidimas nepriklauso nurodytam žanrui</summary>

Užklausa:

```http
GET /api/genres/1/games/16 HTTP/1.1
```

Atsakymas:

```http
HTTP/1.1 404 Not Found
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Not Found",
  "status": 404,
  "traceId": "00-d47d99d5456e60c09557b4d084d76213-c14f28c32aa815c1-00"
}
```

</details>

<details><summary>409 – Antras to paties naudotojo atsiliepimas tam pačiam žaidimui</summary>

Užklausa:

```http
POST /api/genres/14/games/31/reviews HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIs…
Content-Type: application/json

{
  "score": 5,
  "title": "Antras kartas"
}
```

Atsakymas:

```http
HTTP/1.1 409 Conflict
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "Šį žaidimą jau įvertinote. Galite redaguoti savo atsiliepimą.",
  "traceId": "00-d57937cc1f61882fe26f16c4a9032e44-a16d9b2f23a1ac45-00"
}
```

</details>

<details><summary>422 – Neteisingas įvertinimas ir tuščia antraštė</summary>

Užklausa:

```http
POST /api/genres/14/games/31/reviews HTTP/1.1
Authorization: Bearer eyJhbGciOiJIUzI1NiIs…
Content-Type: application/json

{
  "score": 11,
  "title": ""
}
```

Atsakymas:

```http
HTTP/1.1 422 Unprocessable Entity
Content-Type: application/problem+json

{
  "type": "https://tools.ietf.org/html/rfc4918#section-11.2",
  "title": "One or more validation errors occurred.",
  "status": 422,
  "errors": {
    "Score": [
      "Įvertinimas turi būti nuo 1 iki 10."
    ],
    "Title": [
      "Pavadinimas privalomas."
    ]
  },
  "traceId": "00-508a814a09328ae8424ffd1afaf4c35e-217ab77678fca6c6-00"
}
```

</details>

## 5. Išvados

1. Trims hierarchiškai susietiems objektams (Žanras → Žaidimas → Atsiliepimas) realizuota 15 REST metodų su įdėtiniais keliais. Kiekvienas metodas tikrina, ar vaikinis objektas priklauso tėviniam, todėl per neteisingą kelią svetimų duomenų pasiekti negalima (grąžinamas 404).
2. Visos klaidos grąžinamos vienodu `application/problem+json` formatu, o duomenų bazės apribojimų pažeidimai paverčiami kodu 409. Dėl to API negrąžina 500, o naudotojo sąsaja visas klaidas apdoroja vienoje vietoje ir validacijos klaidas parodo prie atitinkamų laukų.
3. Atnaujinimo žetonas laikomas `HttpOnly` slapuke, keičiamas po kiekvieno panaudojimo, o pakartotinai panaudotas žetonas atšaukia visą grandinę. Dėl šios apsaugos klientas turi užtikrinti, kad vienu metu vyktų tik vienas atnaujinimas – kitaip lygiagrečios užklausos atjungtų naudotoją.
4. API ir naudotojo sąsają pateikiant tame pačiame serveryje nereikia CORS, slapukas gali būti `SameSite=Strict`, o visa sistema diegiama kaip viena Azure App Service programa.
5. Naudotojo sąsaja rodo redagavimo ir šalinimo mygtukus pagal API grąžinamas hipermedijos nuorodas, todėl teisių tikrinimo logika yra tik serveryje ir nesikartoja kliente.
6. OpenAPI specifikacija generuojama iš kodo, todėl nesiskiria nuo realizacijos. Sistemą tikrina 152 integraciniai testai su tikra PostgreSQL duomenų baze ir 49 Postman užklausos; GitHub Actions paleidžia testus prieš kiekvieną diegimą į Azure.

## 6. Paleidimas

Paleisti galima arba laikinai per šią nuorodą https://geimingas-g7e7fsgpamcwd7ez.austriaeast-01.azurewebsites.net/

arba su docker:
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
