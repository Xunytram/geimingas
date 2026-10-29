using Geimingas.Api.Data.Entities;

namespace Geimingas.Api.Data.Seed;

/// <summary>Demo content: real games, invented demo users and their reviews.</summary>
public static class SeedData
{
    public record UserSeed(string UserName, UserRole Role);

    public record GenreSeed(string Name, string Description);

    public record GameSeed(
        string Genre, string Title, string Developer, DateOnly ReleaseDate, string Description, int? SteamAppId, string AddedBy);

    public record ReviewSeed(string Game, string Author, int Score, string Title, string Body);

    public static readonly UserSeed[] Users =
    [
        new("admin", UserRole.Admin),
        new("tomas", UserRole.Member),
        new("egle", UserRole.Member),
        new("lukas", UserRole.Member),
        new("ieva", UserRole.Member),
        new("marius", UserRole.Member),
    ];

    public static readonly GenreSeed[] Genres =
    [
        new("Vaidmenų žaidimai", "Žaidimai, kuriuose kuriate savo veikėją, priimate sprendimus ir tobulinate įgūdžius."),
        new("Strategijos", "Planavimas, išteklių valdymas ir taktiniai sprendimai – ėjimais arba realiu laiku."),
        new("Veiksmo nuotykiai", "Kovos, pasaulio tyrinėjimas ir įtraukianti istorija viename."),
        new("Šaudyklės", "Pirmojo ar trečiojo asmens šaudymo žaidimai, kuriuose svarbi reakcija ir taktika."),
        new("Lenktynės", "Automobilių lenktynės – nuo arkadinių iki realistinių simuliatorių."),
        new("Nepriklausomi žaidimai", "Mažų studijų kuriami originalūs žaidimai su savitu stiliumi."),
    ];

    public static readonly GameSeed[] Games =
    [
        new("Vaidmenų žaidimai", "The Witcher 3: Wild Hunt", "CD Projekt Red", new(2015, 5, 19),
            "Raganius Geraltas ieško savo įdukros Ciri karo nuniokotame atvirame pasaulyje.", 292030, "tomas"),
        new("Vaidmenų žaidimai", "Baldur's Gate 3", "Larian Studios", new(2023, 8, 3),
            "Vaidmenų žaidimas pagal Dungeons & Dragons taisykles, kuriame kiekvienas sprendimas keičia istoriją.", 1086940, "egle"),
        new("Vaidmenų žaidimai", "Elden Ring", "FromSoftware", new(2022, 2, 25),
            "Sudėtingas veiksmo RPG atvirame tamsios fantastikos pasaulyje.", 1245620, "tomas"),
        new("Vaidmenų žaidimai", "Cyberpunk 2077", "CD Projekt Red", new(2020, 12, 10),
            "Atviro pasaulio RPG ateities megapolyje Night City, kuriame žaidžiate samdiniu V.", 1091500, "marius"),

        new("Strategijos", "Civilization VI", "Firaxis Games", new(2016, 10, 21),
            "Ėjimais grįsta strategija, kurioje vedate civilizaciją nuo akmens amžiaus iki kosmoso eros.", 289070, "tomas"),
        new("Strategijos", "Age of Empires II: Definitive Edition", "Forgotten Empires", new(2019, 11, 14),
            "Atnaujinta klasikinė realaus laiko strategija apie viduramžių civilizacijas.", 813780, "lukas"),
        new("Strategijos", "XCOM 2", "Firaxis Games", new(2016, 2, 5),
            "Taktinė strategija, kurioje vadovaujate pasipriešinimui prieš ateivių okupaciją.", 268500, "lukas"),
        new("Strategijos", "StarCraft II: Wings of Liberty", "Blizzard Entertainment", new(2010, 7, 27),
            "Mokslinės fantastikos realaus laiko strategija apie terranų, zergų ir protosų karą.", null, "lukas"),

        new("Veiksmo nuotykiai", "God of War", "Santa Monica Studio", new(2018, 4, 20),
            "Kratos ir jo sūnus Atreus keliauja per Skandinavijos mitologijos pasaulius.", 1593500, "ieva"),
        new("Veiksmo nuotykiai", "Red Dead Redemption 2", "Rockstar Games", new(2018, 10, 26),
            "Laukinių Vakarų nuotykis apie Arthurą Morganą ir Van der Lindės gaujos žlugimą.", 1174180, "marius"),
        new("Veiksmo nuotykiai", "Ghost of Tsushima", "Sucker Punch Productions", new(2020, 7, 17),
            "Samurajus Jinas Sakai gina Tsushimos salą nuo mongolų invazijos.", 2215430, "egle"),
        new("Veiksmo nuotykiai", "Sekiro: Shadows Die Twice", "FromSoftware", new(2019, 3, 22),
            "Šinobio kerštas feodalinėje Japonijoje su tikslia kardų kovos sistema.", 814380, "ieva"),
        new("Veiksmo nuotykiai", "The Legend of Zelda: Breath of the Wild", "Nintendo", new(2017, 3, 3),
            "Linkas tyrinėja milžinišką Hairulio karalystę ir kovoja su Ganonu.", null, "ieva"),

        new("Šaudyklės", "DOOM Eternal", "id Software", new(2020, 3, 20),
            "Greito tempo šaudyklė, kurioje Doom Slayer kovoja su pragaro demonais.", 782330, "tomas"),
        new("Šaudyklės", "Counter-Strike 2", "Valve", new(2023, 9, 27),
            "Komandinė taktinė šaudyklė, kurioje susiremia teroristų ir specialiųjų pajėgų komandos.", 730, "marius"),
        new("Šaudyklės", "Half-Life 2", "Valve", new(2004, 11, 16),
            "Gordonas Freemanas kovoja su Kombinatu distopiniame City 17 mieste.", 220, "lukas"),

        new("Lenktynės", "Forza Horizon 5", "Playground Games", new(2021, 11, 9),
            "Atviro pasaulio lenktynės po spalvingą Meksiką su šimtais automobilių.", 1551360, "marius"),
        new("Lenktynės", "Gran Turismo 7", "Polyphony Digital", new(2022, 3, 4),
            "Realistinis vairavimo simuliatorius su didžiule automobilių kolekcija.", null, "lukas"),
        new("Lenktynės", "Mario Kart 8 Deluxe", "Nintendo", new(2017, 4, 28),
            "Linksmos kartingų lenktynės su Nintendo personažais ir netikėtais daiktais.", null, "egle"),

        new("Nepriklausomi žaidimai", "Hollow Knight", "Team Cherry", new(2017, 2, 24),
            "Ranka pieštas metroidvania nuotykis po požeminę vabzdžių karalystę Hallownest.", 367520, "ieva"),
        new("Nepriklausomi žaidimai", "Hades", "Supergiant Games", new(2020, 9, 17),
            "Roguelike veiksmo žaidimas, kuriame Zagreus bando pabėgti iš požemio karalystės.", 1145360, "tomas"),
        new("Nepriklausomi žaidimai", "Stardew Valley", "ConcernedApe", new(2016, 2, 26),
            "Ūkio simuliatorius, kuriame atgaivinate senelio ūkį ir susipažįstate su kaimo gyventojais.", 413150, "egle"),
        new("Nepriklausomi žaidimai", "Celeste", "Extremely OK Games", new(2018, 1, 25),
            "Sudėtingas platforminis žaidimas apie Madeline kopimą į Celeste kalną.", 504230, "egle"),
    ];

    public static readonly ReviewSeed[] Reviews =
    [
        new("The Witcher 3: Wild Hunt", "tomas", 10, "Geriausias mano žaistas RPG", "Šalutinės užduotys čia įdomesnės nei kitų žaidimų pagrindinės istorijos."),
        new("Elden Ring", "tomas", 9, "Sunku, bet verta", "Pasaulis kupinas paslapčių, o kiekviena pergalė prieš bosą tikrai džiugina."),
        new("DOOM Eternal", "tomas", 9, "Gryna energija", "Greitas tempas ir puikus garso takelis neleidžia sustoti nė minutei."),
        new("Counter-Strike 2", "tomas", 7, "Klasika naujame variklyje", "Atrodo geriau nei anksčiau, bet serverių našumas dar ne visada stabilus."),
        new("Civilization VI", "tomas", 8, "Dar vienas ėjimas...", "Lengva prarasti laiko nuovoką, nors kompiuterio priešininkai galėtų būti protingesni."),
        new("Hades", "tomas", 9, "Puikiai sukurta kartojimo kilpa", "Kiekvienas bandymas atskleidžia vis daugiau istorijos."),
        new("Forza Horizon 5", "tomas", 8, "Gražiausios lenktynės", "Meksikos peizažai nuostabūs, tik po kelių dešimčių valandų užduotys ima kartotis."),

        new("Stardew Valley", "egle", 10, "Ramybės oazė", "Ūkininkavimas, draugystės su kaimo gyventojais ir begalė smulkių detalių."),
        new("Baldur's Gate 3", "egle", 10, "Sprendimai tikrai turi reikšmę", "Retai kuriame žaidime pasaulis taip reaguoja į kiekvieną pasirinkimą."),
        new("The Witcher 3: Wild Hunt", "egle", 9, "Įsimintini personažai", "Istorija ir dialogai parašyti puikiai, tik kovos sistema kiek monotoniška."),
        new("Celeste", "egle", 9, "Sudėtingas ir jautrus", "Tikslus platforminis žaidimas su prasminga istorija apie nerimą."),
        new("Ghost of Tsushima", "egle", 8, "Kaip gyvas paveikslas", "Nepaprastai graži sala, nors atviro pasaulio užduotys gana tipinės."),
        new("Mario Kart 8 Deluxe", "egle", 8, "Smagu su draugais", "Geriausia žaisti kartu viename kambaryje."),
        new("Cyberpunk 2077", "egle", 6, "Po atnaujinimų – daug geriau", "Pradžioje buvo daug klaidų, dabar žaidimas pagaliau atskleidžia savo potencialą."),

        new("Age of Empires II: Definitive Edition", "lukas", 9, "Vaikystės prisiminimai", "Atnaujinta grafika ir daugybė civilizacijų – klasika, kuri nesensta."),
        new("StarCraft II: Wings of Liberty", "lukas", 8, "Strategijų etalonas", "Puikiai subalansuotos rasės, tačiau pradedančiajam varžytis internete sunku."),
        new("XCOM 2", "lukas", 8, "Kiekvienas ėjimas svarbus", "Įtemptos taktinės kovos, nors prašauti esant 95 % tikimybei kartais erzina."),
        new("Half-Life 2", "lukas", 10, "Laiko išbandymą atlaikęs šedevras", "Fizikos galvosūkiai ir nenutrūkstamas pasakojimas vis dar įspūdingi."),
        new("Elden Ring", "lukas", 7, "Ne visiems", "Pasaulis įspūdingas, bet sudėtingumas ne kartą privertė padėti pultelį."),
        new("Red Dead Redemption 2", "lukas", 9, "Lėtas, bet nepakartojamas", "Detalumas stulbina, nors pradžia gali pasirodyti per lėta."),
        new("Gran Turismo 7", "lukas", 7, "Automobilių enciklopedija", "Vairavimo pojūtis puikus, bet mikromokėjimai nuvilia."),

        new("Hollow Knight", "ieva", 10, "Nuostabus pasaulis", "Ranka pieštas stilius, atmosfera ir iššūkiai – vienas geriausių metroidvania žaidimų."),
        new("The Legend of Zelda: Breath of the Wild", "ieva", 10, "Laisvė tyrinėti", "Galima eiti bet kur ir kiekvieną problemą spręsti savaip."),
        new("God of War", "ieva", 9, "Tėvo ir sūnaus istorija", "Emocinga istorija ir sunkūs, bet teisingi mūšiai."),
        new("Hades", "ieva", 10, "Neįmanoma sustoti", "Puiki kova, žavūs dievai ir daug humoro."),
        new("Sekiro: Shadows Die Twice", "ieva", 8, "Kantrybės mokykla", "Kardų kovos ritmas reikalauja daug pastangų, bet atsiperka."),
        new("Baldur's Gate 3", "ieva", 9, "Kaip stalo žaidimas ekrane", "Puikiai perteikia D&D dvasią, tik inventoriaus valdymas painus."),
        new("Stardew Valley", "ieva", 8, "Jaukus", "Puikus žaidimas vakarams, nors ilgainiui darbai tampa rutina."),

        new("Cyberpunk 2077", "marius", 8, "Night City įtraukia", "Miestas atrodo įspūdingai, o pagrindinė istorija stipri."),
        new("Counter-Strike 2", "marius", 8, "Vis dar geriausias komandinis šaudyklis", "Taktika ir komandinis darbas čia svarbesni nei reakcija."),
        new("Forza Horizon 5", "marius", 9, "Lenktynės visiems", "Tinka ir pradedantiesiems, ir patyrusiems žaidėjams."),
        new("DOOM Eternal", "marius", 8, "Adrenalinas", "Puikus veiksmas, tik platforminiai intarpai kiek nereikalingi."),
        new("Red Dead Redemption 2", "marius", 10, "Geriausias vesternas", "Arthuro Morgano istorija išliks atmintyje ilgam."),
        new("Civilization VI", "marius", 7, "Gera, bet ilga", "Viena partija gali trukti kelis vakarus."),
        new("Ghost of Tsushima", "marius", 9, "Samurajaus kelias", "Kovos sistema ir vizualinis stilius be priekaištų."),
    ];

    public static string? SteamCoverUrl(int? steamAppId) =>
        steamAppId is null ? null : $"https://cdn.cloudflare.steamstatic.com/steam/apps/{steamAppId}/header.jpg";
}
