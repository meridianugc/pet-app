using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The fronts of the streets abroad (TownEuro.cs says when they're put up): the body of a building
    /// from its cut-stone foot to its chimneys, and close up its shops, gates, shutters, balconies,
    /// flower boxes, washing and pipes.
    public partial class Town
    {
        static readonly MainShop[] ItalyUnits =
        {
            new MainShop { Name = "Bar Aurora", Color = "#5B2A24", Kind = "bakery", Frame = "#3A2417", Awning = "#8E2F2A" },
            new MainShop { Name = "Trattoria al Pozzo", Color = "#3E5A38", Kind = "diner", Frame = "#2A1C14", Awning = "#3F6A45" },
            new MainShop { Name = "Forno Antico", Color = "#8E6B33", Kind = "bakery", Frame = "#4B3417", Awning = "#C98F4E" },
            new MainShop { Name = "Alimentari Bruni", Color = "#A8322A", Kind = "deli", Frame = "#2F3B2C", Awning = "#A8322A" },
            new MainShop { Name = "Libreria Minerva", Color = "#27405A", Kind = "books", Frame = "#1D2B3A" },
            new MainShop { Name = "Fiori di Lia", Color = "#4C6B45", Kind = "flowers", Frame = "#EFE8DA", Awning = "#7FA574" },
            new MainShop { Name = "Farmacia Centrale", Color = "#1F7A4E", Kind = "pharmacy", Frame = "#DDE5E1" },
            new MainShop { Name = "Pelletteria Corsi", Color = "#6A3E22", Kind = "clothes", Frame = "#2A1A10" },
            new MainShop { Name = "Osteria della Luna", Color = "#20242F", Kind = "diner", Frame = "#4A2F1C", Awning = "#2B3550" },
            new MainShop { Name = "Sartoria Vitale", Color = "#2E2B29", Kind = "clothes", Frame = "#141312" },
            new MainShop { Name = "Giocattoli Nino", Color = "#C4761A", Kind = "toys", Frame = "#F1EADC", Awning = "#E3A13C" },
            new MainShop { Name = "Gelateria Neve", Color = "#C9708A", Kind = "bakery", Frame = "#F4ECE0", Awning = "#E9A9BC" },
            new MainShop { Name = "Pizzeria Fuoco", Color = "#9E2B20", Kind = "diner", Frame = "#28160F", Awning = "#B9382B" },
            new MainShop { Name = "Barbiere Tonio", Color = "#2F3542", Kind = "salon", Frame = "#EDE9E0", Awning = "#A33232" },
            new MainShop { Name = "Enoteca Rossi", Color = "#5A1F2C", Kind = "books", Frame = "#2B1512", Awning = "#6E2A3A" },
            new MainShop { Name = "Moda Celeste", Color = "#3E6F86", Kind = "clothes", Frame = "#EFE9DC" },
            new MainShop { Name = "Ceramiche Sole", Color = "#1F5F8A", Kind = "toys", Frame = "#F3ECDD" },
            new MainShop { Name = "Biciclette Falco", Color = "#C9502A", Kind = "parts", Frame = "#26282B" },
            new MainShop { Name = "Banco Aurelio", Color = "#1E3A5F", Kind = "desk", Frame = "#1A2636" },
            new MainShop { Name = "Pasticceria Dolce", Color = "#8A5A6E", Kind = "bakery", Frame = "#F1E8E0", Awning = "#C98FA5" },
            new MainShop { Name = "Lavanderia Blu", Color = "#2F6FA8", Kind = "laundry", Frame = "#D5DDE4" },
            new MainShop { Name = "Ottica Bellini", Color = "#1F6E73", Kind = "clinic", Frame = "#1D3B3E" },
        };
        static readonly MainShop[] SwedenUnits =
        {
            new MainShop { Name = "Kaffe Linnéa", Color = "#2F4A3C", Kind = "bakery", Frame = "#22352C", Awning = "#3F6A55" },
            new MainShop { Name = "Bokhandeln", Color = "#1F3F5A", Kind = "books", Frame = "#1B2E3E" },
            new MainShop { Name = "Bageri Svala", Color = "#8E6B33", Kind = "bakery", Frame = "#F1EADC", Awning = "#D9B36A" },
            new MainShop { Name = "Blomsterboden", Color = "#5A7A50", Kind = "flowers", Frame = "#EFE8DA", Awning = "#8FB483" },
            new MainShop { Name = "Restaurang Eken", Color = "#33291F", Kind = "diner", Frame = "#5A3B22" },
            new MainShop { Name = "Apotek Kronan", Color = "#237F53", Kind = "pharmacy", Frame = "#E4EAE4" },
            new MainShop { Name = "Ullboden", Color = "#8A3A34", Kind = "clothes", Frame = "#F1ECE0", Awning = "#A8524A" },
            new MainShop { Name = "Livs & Delikatess", Color = "#1E5A7A", Kind = "deli", Frame = "#E9E4DA", Awning = "#2F7FA8" },
            new MainShop { Name = "Nordform", Color = "#24272C", Kind = "tech", Frame = "#15181D" },
            new MainShop { Name = "Frisör Alva", Color = "#6E4A5E", Kind = "salon", Frame = "#EFE8E4" },
            new MainShop { Name = "Leksaksladan", Color = "#C9902A", Kind = "toys", Frame = "#F3ECDD", Awning = "#E3B34C" },
            new MainShop { Name = "Sillkällaren", Color = "#2B4A66", Kind = "diner", Frame = "#1D2B38", Awning = "#3A5F82" },
            new MainShop { Name = "Cykelverkstan", Color = "#B5472E", Kind = "parts", Frame = "#26282B" },
            new MainShop { Name = "Norrbanken", Color = "#2A3F5C", Kind = "desk", Frame = "#1C2A3C" },
            new MainShop { Name = "Glas & Trä", Color = "#4E6E78", Kind = "toys", Frame = "#D9CBB0" },
            new MainShop { Name = "Friluft", Color = "#3E5A34", Kind = "clothes", Frame = "#2A3322" },
            new MainShop { Name = "Konditori Rosen", Color = "#A85A6E", Kind = "bakery", Frame = "#F4ECE4", Awning = "#D090A0" },
            new MainShop { Name = "Tvättstugan", Color = "#3F7FA0", Kind = "laundry", Frame = "#E1E8EC" },
            new MainShop { Name = "Optik Norr", Color = "#2C6E78", Kind = "clinic", Frame = "#E3EAEC" },
            new MainShop { Name = "Vinylhuset", Color = "#33244F", Kind = "books", Frame = "#20182F" },
        };
        static readonly MainShop[] FranceUnits =
        {
            new MainShop { Name = "Boulangerie Julien", Color = "#7A4A22", Kind = "bakery", Frame = "#3A2414", Awning = "#B98544" },
            new MainShop { Name = "Café de la Paix", Color = "#1F4E3C", Kind = "diner", Frame = "#1A2E24", Awning = "#1F5C45" },
            new MainShop { Name = "Fromagerie Laurent", Color = "#C9A24A", Kind = "deli", Frame = "#F3ECDA", Awning = "#E0BE68" },
            new MainShop { Name = "Librairie du Pont", Color = "#1E4A36", Kind = "books", Frame = "#14281E" },
            new MainShop { Name = "Fleurs Violette", Color = "#6A4A7E", Kind = "flowers", Frame = "#EFE8E4", Awning = "#9A7AB0" },
            new MainShop { Name = "Pharmacie", Color = "#1F8A4E", Kind = "pharmacy", Frame = "#E4EAE4" },
            new MainShop { Name = "Maison Delacour", Color = "#1C1C1E", Kind = "clothes", Frame = "#0F0F10" },
            new MainShop { Name = "Bistrot Lucien", Color = "#8E1F24", Kind = "diner", Frame = "#4A1418", Awning = "#A8262C" },
            new MainShop { Name = "Pâtisserie Rose", Color = "#C9708A", Kind = "bakery", Frame = "#F6EDE8", Awning = "#E6A3B6" },
            new MainShop { Name = "Cave à Vins", Color = "#5A1F2C", Kind = "deli", Frame = "#2B1512", Awning = "#6E2A3A" },
            new MainShop { Name = "Parfums Éloise", Color = "#B08D4A", Kind = "clothes", Frame = "#1E1B18" },
            new MainShop { Name = "Jouets Pierrot", Color = "#2F6FA8", Kind = "toys", Frame = "#F1EADC", Awning = "#4A8EC8" },
            new MainShop { Name = "Coiffure Margot", Color = "#3A4250", Kind = "salon", Frame = "#EDE9E0" },
            new MainShop { Name = "Tabac Presse", Color = "#B8322E", Kind = "books", Frame = "#2A1A18", Awning = "#C8423C" },
            new MainShop { Name = "Crêperie Bretonne", Color = "#27405A", Kind = "diner", Frame = "#1D2B3A", Awning = "#3A5F82" },
            new MainShop { Name = "Galerie Vidal", Color = "#E6E2D8", Kind = "desk", Frame = "#2A2A2C" },
            new MainShop { Name = "Chocolats Armand", Color = "#4A2A1C", Kind = "bakery", Frame = "#C9A86A", Awning = "#5E3826" },
            new MainShop { Name = "Vélos Rapide", Color = "#D08A1F", Kind = "parts", Frame = "#26282B" },
            new MainShop { Name = "Banque du Nord", Color = "#1B2F63", Kind = "desk", Frame = "#141E38" },
            new MainShop { Name = "Blanchisserie", Color = "#3F8FB0", Kind = "laundry", Frame = "#E1E8EC" },
            new MainShop { Name = "Optique Rivoli", Color = "#2C5E68", Kind = "clinic", Frame = "#E3EAEC" },
            new MainShop { Name = "Chapeaux Colette", Color = "#7E5A8A", Kind = "clothes", Frame = "#F1ECE6", Awning = "#A886B4" },
        };
        static readonly MainShop[] UkUnits =
        {
            new MainShop { Name = "Hartley's Bakery", Color = "#7A4A22", Kind = "bakery", Frame = "#F1EADC", Awning = "#C9A24A" },
            new MainShop { Name = "The Bell & Hare", Color = "#1F3A2A", Kind = "diner", Frame = "#14241A" },
            new MainShop { Name = "Pemberton Books", Color = "#1E3A5A", Kind = "books", Frame = "#142638" },
            new MainShop { Name = "Boon Chemist", Color = "#1B4F8A", Kind = "pharmacy", Frame = "#E4EAEE" },
            new MainShop { Name = "Whitlock & Sons Tailors", Color = "#1C1C1E", Kind = "clothes", Frame = "#0F0F10" },
            new MainShop { Name = "Corner Shop & Off Licence", Color = "#C8322E", Kind = "deli", Frame = "#E9E4DA", Awning = "#C8322E" },
            new MainShop { Name = "Marlow Tea Merchants", Color = "#2F5A4A", Kind = "deli", Frame = "#C9A86A", Awning = "#2F5A4A" },
            new MainShop { Name = "Flower & Vine", Color = "#6A7E4A", Kind = "flowers", Frame = "#EFE8E4", Awning = "#8FA86A" },
            new MainShop { Name = "Sherwood's Fish & Chips", Color = "#1F5F8A", Kind = "diner", Frame = "#E3EAEC", Awning = "#2F7FA8" },
            new MainShop { Name = "Kingsley Umbrellas", Color = "#4A1F2C", Kind = "clothes", Frame = "#2B1512" },
            new MainShop { Name = "The Toy Cupboard", Color = "#B8322E", Kind = "toys", Frame = "#F3ECDD", Awning = "#D9534F" },
            new MainShop { Name = "Dalton Barbers", Color = "#24343F", Kind = "salon", Frame = "#EDE9E0" },
            new MainShop { Name = "Sterling Bank", Color = "#1B2F4A", Kind = "desk", Frame = "#141E2E" },
            new MainShop { Name = "Maple Street Records", Color = "#5E2F6A", Kind = "books", Frame = "#20182F" },
            new MainShop { Name = "Spoke & Chain Cycles", Color = "#D08A1F", Kind = "parts", Frame = "#26282B" },
            new MainShop { Name = "Launderette", Color = "#3F8FB0", Kind = "laundry", Frame = "#E1E8EC" },
            new MainShop { Name = "Finch Opticians", Color = "#2C5E68", Kind = "clinic", Frame = "#E3EAEC" },
            new MainShop { Name = "Saffron House", Color = "#A84A1F", Kind = "diner", Frame = "#3A1A10", Awning = "#C8622E" },
            new MainShop { Name = "Granny Ames Sweets", Color = "#C9708A", Kind = "bakery", Frame = "#F6EDE8", Awning = "#E6A3B6" },
            new MainShop { Name = "Carter Electricals", Color = "#24272C", Kind = "tech", Frame = "#15181D" },
            new MainShop { Name = "Estate Agents Hobb & Lane", Color = "#E6E2D8", Kind = "desk", Frame = "#22423A" },
            new MainShop { Name = "Highgrove Hats", Color = "#3E5A4A", Kind = "clothes", Frame = "#F1ECE6", Awning = "#5E7E6A" },
        };
        static readonly MainShop[] ScotUnits =
        {
            new MainShop { Name = "MacLeod Kiltmakers", Color = "#1F4E3A", Kind = "clothes", Frame = "#12281E" }, new MainShop { Name = "The Whisky Room", Color = "#4A2A16", Kind = "deli", Frame = "#26150C", Awning = "#6E4424" }, new MainShop { Name = "Highland Woollens", Color = "#8E1F2A", Kind = "clothes", Frame = "#F1EADC", Awning = "#8E1F2A" }, new MainShop { Name = "Auld Alliance Bistro", Color = "#1B2F63", Kind = "diner", Frame = "#101C3A" }, new MainShop { Name = "Armchair Books", Color = "#5E3A22", Kind = "books", Frame = "#2B1A10" }, new MainShop { Name = "Shortbread House", Color = "#A32A34", Kind = "bakery", Frame = "#F6EDE0", Awning = "#A32A34" },
            new MainShop { Name = "The Stag & Thistle", Color = "#3F2A5E", Kind = "diner", Frame = "#1F1430" }, new MainShop { Name = "Fraser Fishmongers", Color = "#1F6A8A", Kind = "deli", Frame = "#E3EAEC", Awning = "#2F7FA8" }, new MainShop { Name = "Royal Mile Armoury", Color = "#23262B", Kind = "parts", Frame = "#101214" }, new MainShop { Name = "Fudge Kitchen", Color = "#C9708A", Kind = "bakery", Frame = "#F6EDE8", Awning = "#E6A3B6" }, new MainShop { Name = "Campbell Chemist", Color = "#1B5F8A", Kind = "pharmacy", Frame = "#E4EAEE" }, new MainShop { Name = "Munro Outdoor", Color = "#D0701F", Kind = "clothes", Frame = "#26282B" },
            new MainShop { Name = "Bagpipe Galore", Color = "#8E1F2A", Kind = "books", Frame = "#3A0E14" }, new MainShop { Name = "Clyde & Forth Bank", Color = "#1B2F4A", Kind = "desk", Frame = "#141E2E" }, new MainShop { Name = "Thistle Flowers", Color = "#6E4E8E", Kind = "flowers", Frame = "#EFE8E4", Awning = "#9A7EB8" }, new MainShop { Name = "Baird Barbers", Color = "#24343F", Kind = "salon", Frame = "#EDE9E0" }, new MainShop { Name = "Cairngorm Coffee", Color = "#3E5A4A", Kind = "bakery", Frame = "#E9E4DA", Awning = "#3E5A4A" }, new MainShop { Name = "Nessie's Toy Shop", Color = "#2F8F7A", Kind = "toys", Frame = "#F3ECDD", Awning = "#4FB09A" },
        };
        static readonly MainShop[] IrishUnits =
        {
            new MainShop { Name = "O'Malley's", Color = "#7A1F22", Kind = "diner", Frame = "#2B0E10" }, new MainShop { Name = "Brennan Bakery", Color = "#C9862E", Kind = "bakery", Frame = "#F6EDE0", Awning = "#C9862E" }, new MainShop { Name = "Liberty Books", Color = "#1F4E3A", Kind = "books", Frame = "#12281E" }, new MainShop { Name = "Aran Sweaters", Color = "#EDE6D2", Kind = "clothes", Frame = "#2F4A3E" }, new MainShop { Name = "The Gilded Harp", Color = "#1C1C1E", Kind = "diner", Frame = "#C9A227" }, new MainShop { Name = "Sweeney's Chemist", Color = "#2F6E8C", Kind = "pharmacy", Frame = "#E4EAEE" },
            new MainShop { Name = "Molly's Flowers", Color = "#B8658A", Kind = "flowers", Frame = "#EFE8E4", Awning = "#D98AAE" }, new MainShop { Name = "Celtic Silver", Color = "#24343F", Kind = "desk", Frame = "#12202A" }, new MainShop { Name = "Kavanagh Records", Color = "#5E2F6A", Kind = "books", Frame = "#20182F" }, new MainShop { Name = "The Chowder Pot", Color = "#1F6A8A", Kind = "diner", Frame = "#E3EAEC", Awning = "#2F7FA8" }, new MainShop { Name = "Byrne & Daughters Grocers", Color = "#2F7A46", Kind = "deli", Frame = "#EFE9DA", Awning = "#2F7A46" }, new MainShop { Name = "Fitzgerald Tailors", Color = "#1F2A38", Kind = "clothes", Frame = "#141A24" },
            new MainShop { Name = "Shamrock Sports", Color = "#1E8A4A", Kind = "clothes", Frame = "#F2F0EA", Awning = "#1E8A4A" }, new MainShop { Name = "Dolan's Barber", Color = "#8E3A2C", Kind = "salon", Frame = "#EDE9E0" }, new MainShop { Name = "Bank of the Liffey", Color = "#1B2F4A", Kind = "desk", Frame = "#141E2E" }, new MainShop { Name = "Fiddle & Bow", Color = "#7A4A22", Kind = "parts", Frame = "#2E1A0C" }, new MainShop { Name = "Buttermilk Café", Color = "#E2B23E", Kind = "bakery", Frame = "#F6EDE0", Awning = "#E2B23E" }, new MainShop { Name = "The Pink Door Sweets", Color = "#D9708E", Kind = "toys", Frame = "#F6EDE8", Awning = "#E6A3B6" },
        };
        static readonly MainShop[] JapanUnits =
        {
            new MainShop { Name = "らーめん 一番", Color = "#B3140F", Kind = "diner", Frame = "#2A1A16", Awning = "#B3140F" }, new MainShop { Name = "KONBINI 24", Color = "#0E8A5A", Kind = "deli", Frame = "#E9EDEC" }, new MainShop { Name = "本 BOOKS", Color = "#1C5A3C", Kind = "books", Frame = "#22282C" }, new MainShop { Name = "寿司 川", Color = "#0F3D66", Kind = "diner", Frame = "#3A2A1E", Awning = "#1E3A6E" }, new MainShop { Name = "ゲーム GAME CITY", Color = "#17104A", Kind = "tech", Frame = "#15171B" }, new MainShop { Name = "薬 HIMAWARI", Color = "#F2C230", Kind = "pharmacy", Frame = "#E9EDEC" },
            new MainShop { Name = "喫茶 HOSHI", Color = "#5B3A22", Kind = "bakery", Frame = "#2A1A16", Awning = "#7A5236" }, new MainShop { Name = "古着 DENIM ROOM", Color = "#2F4A6E", Kind = "clothes", Frame = "#22282C" }, new MainShop { Name = "花 HANA", Color = "#C94F7A", Kind = "flowers", Frame = "#F3EEE8", Awning = "#E8A0B8" }, new MainShop { Name = "電気 DENKI", Color = "#E8101C", Kind = "tech", Frame = "#22282C" }, new MainShop { Name = "床屋 BARBER", Color = "#F2F0EA", Kind = "salon", Frame = "#1E4FA3" }, new MainShop { Name = "牛丼 GYUDON", Color = "#F47A1A", Kind = "diner", Frame = "#2A1A16" },
            new MainShop { Name = "着物 KIMONO", Color = "#6A3F7A", Kind = "clothes", Frame = "#3A2A1E", Awning = "#6A3F7A" }, new MainShop { Name = "銀行 BANK", Color = "#1E3F8A", Kind = "desk", Frame = "#22282C" }, new MainShop { Name = "レコード RECORDS", Color = "#17191C", Kind = "books", Frame = "#C9862E" }, new MainShop { Name = "お茶 TEA", Color = "#3E6A3A", Kind = "bakery", Frame = "#3A2A1E", Awning = "#3E6A3A" }, new MainShop { Name = "自転車 CYCLES", Color = "#C8372D", Kind = "parts", Frame = "#22282C" }, new MainShop { Name = "クリーニング", Color = "#3F8FB0", Kind = "laundry", Frame = "#E9EDEC" },
        };
        static readonly MainShop[] DutchUnits =
        {
            new MainShop { Name = "Albert's Kaas", Color = "#F2C230", Kind = "deli", Frame = "#2B2620", Awning = "#F2C230" }, new MainShop { Name = "Fietsen Jansen", Color = "#1F5C99", Kind = "parts", Frame = "#22282C" }, new MainShop { Name = "De Tulpenbol", Color = "#E86FA0", Kind = "flowers", Frame = "#EFE8E4", Awning = "#E86FA0" }, new MainShop { Name = "Bakker Bart & Zn", Color = "#C9862E", Kind = "bakery", Frame = "#F6EDE0", Awning = "#C9862E" }, new MainShop { Name = "Café 't Hoekje", Color = "#3A2418", Kind = "diner", Frame = "#241610" }, new MainShop { Name = "Boekhandel Spui", Color = "#1F4E3C", Kind = "books", Frame = "#12281E" },
            new MainShop { Name = "Delfts Blauw", Color = "#1E4FA3", Kind = "desk", Frame = "#F4F2EA", Awning = "#2F6CA8" }, new MainShop { Name = "Drogisterij De Gaper", Color = "#2F7A55", Kind = "pharmacy", Frame = "#E4EAE4" }, new MainShop { Name = "Klompen & Co", Color = "#E8B93A", Kind = "clothes", Frame = "#5B3A2A" }, new MainShop { Name = "Snoepwinkel Pippa", Color = "#E0507A", Kind = "toys", Frame = "#F6EDE8", Awning = "#F2A3BA" }, new MainShop { Name = "Platenzaak Concerto", Color = "#17191C", Kind = "books", Frame = "#C9A227" }, new MainShop { Name = "Stoffen & Knopen", Color = "#7A3F8E", Kind = "clothes", Frame = "#F1EADC" },
            new MainShop { Name = "Kapper Kees", Color = "#24343F", Kind = "salon", Frame = "#EDE9E0" }, new MainShop { Name = "Bank van de Amstel", Color = "#1B2F63", Kind = "desk", Frame = "#141E2E" }, new MainShop { Name = "Vintage Negen", Color = "#C9643A", Kind = "clothes", Frame = "#2B2F36", Awning = "#E08A5E" }, new MainShop { Name = "De Koffiebrander", Color = "#5B3A22", Kind = "bakery", Frame = "#E9E0D0", Awning = "#5B3A22" }, new MainShop { Name = "Rijstafel Bali", Color = "#A32A34", Kind = "diner", Frame = "#F0E2B8" }, new MainShop { Name = "Lampen Licht", Color = "#E8902E", Kind = "tech", Frame = "#22282C" },
        };
        static readonly MainShop[] BelgianUnits =
        {
            new MainShop { Name = "Chocolatier Mertens", Color = "#5B2A1E", Kind = "bakery", Frame = "#F1E2C8", Awning = "#5B2A1E" }, new MainShop { Name = "Wafelhuis", Color = "#E8B93A", Kind = "bakery", Frame = "#5B3A2A", Awning = "#E8B93A" }, new MainShop { Name = "Bières de Belgique", Color = "#8E2F2A", Kind = "deli", Frame = "#2B1A10" }, new MainShop { Name = "Brasserie Royale", Color = "#1F4E3C", Kind = "diner", Frame = "#C9A227", Awning = "#1F4E3C" }, new MainShop { Name = "Dentelles Claes", Color = "#E9E4D8", Kind = "clothes", Frame = "#2F3A4E" }, new MainShop { Name = "Librairie Tintamarre", Color = "#1F6CA8", Kind = "books", Frame = "#F0EDE4", Awning = "#F2C230" },
            new MainShop { Name = "Speculoos Dewitte", Color = "#A85A2A", Kind = "bakery", Frame = "#F6EDE0", Awning = "#A85A2A" }, new MainShop { Name = "Pharmacie du Sablon", Color = "#2F7A55", Kind = "pharmacy", Frame = "#E4EAE4" }, new MainShop { Name = "Antiek Van Loo", Color = "#4A3A2C", Kind = "desk", Frame = "#22180E" }, new MainShop { Name = "Bloemen Sofie", Color = "#C94F7A", Kind = "flowers", Frame = "#EFE8E4", Awning = "#E8A0B8" }, new MainShop { Name = "Diamant De Keyser", Color = "#17263F", Kind = "desk", Frame = "#C9CED6" }, new MainShop { Name = "Mode Zuid", Color = "#1C1D20", Kind = "clothes", Frame = "#E8E4DA" },
            new MainShop { Name = "Frituur Max", Color = "#D9303A", Kind = "diner", Frame = "#F2C230", Awning = "#D9303A" }, new MainShop { Name = "Coiffeur Lucas", Color = "#24343F", Kind = "salon", Frame = "#EDE9E0" }, new MainShop { Name = "Cycles Merckaert", Color = "#2F6CA8", Kind = "parts", Frame = "#22282C" }, new MainShop { Name = "Speelgoed Pollepel", Color = "#E0702A", Kind = "toys", Frame = "#F3ECDD", Awning = "#E0702A" }, new MainShop { Name = "Bank van Brabant", Color = "#1B2F4A", Kind = "desk", Frame = "#141E2E" }, new MainShop { Name = "Moules & Frites", Color = "#1F6A8A", Kind = "diner", Frame = "#E3EAEC", Awning = "#2F7FA8" },
        };
        static readonly MainShop[] GermanUnits =
        {
            new MainShop { Name = "Späti Nummer Eins", Color = "#F2C230", Kind = "deli", Frame = "#17191C", Awning = "#F2C230" }, new MainShop { Name = "Bäckerei Sommer", Color = "#A8743C", Kind = "bakery", Frame = "#F1E2C8", Awning = "#A8743C" }, new MainShop { Name = "Currywurst Kalle", Color = "#C8322E", Kind = "diner", Frame = "#F2C230", Awning = "#C8322E" }, new MainShop { Name = "Buchhandlung Fuchs", Color = "#2F4A3A", Kind = "books", Frame = "#EDE6D6" }, new MainShop { Name = "Plattenladen 33", Color = "#17191C", Kind = "tech", Frame = "#E0702A" }, new MainShop { Name = "Apotheke am Markt", Color = "#C8202E", Kind = "pharmacy", Frame = "#F2F4F4" },
            new MainShop { Name = "Blumen Lotte", Color = "#5E8A4A", Kind = "flowers", Frame = "#F0EDE4", Awning = "#5E8A4A" }, new MainShop { Name = "Café Morgenrot", Color = "#8E3A32", Kind = "bakery", Frame = "#E9DFCB", Awning = "#8E3A32" }, new MainShop { Name = "Secondhand Hansa", Color = "#6E4A8E", Kind = "clothes", Frame = "#EFE8DA" }, new MainShop { Name = "Optik Brandt", Color = "#1F4E8C", Kind = "desk", Frame = "#E4E8EC" }, new MainShop { Name = "Döner Palast", Color = "#C8322E", Kind = "diner", Frame = "#F4F0E6", Awning = "#C8322E" }, new MainShop { Name = "Radhaus Wedding", Color = "#2F6CA8", Kind = "parts", Frame = "#22282C" },
            new MainShop { Name = "Friseur Schnittig", Color = "#24343F", Kind = "salon", Frame = "#EDE9E0" }, new MainShop { Name = "Spielzeug Bärchen", Color = "#E0A030", Kind = "toys", Frame = "#F6EFE0", Awning = "#E0A030" }, new MainShop { Name = "Sparkasse Nord", Color = "#C8202E", Kind = "desk", Frame = "#22282C" }, new MainShop { Name = "Feinkost Weber", Color = "#7A1F2B", Kind = "deli", Frame = "#E8D9B8", Awning = "#7A1F2B" }, new MainShop { Name = "Mode am Tor", Color = "#17191C", Kind = "clothes", Frame = "#C9C2B4" }, new MainShop { Name = "Eiscafé Venezia", Color = "#E88FA8", Kind = "bakery", Frame = "#F8F2EA", Awning = "#E88FA8" },
        };
        static readonly MainShop[] SwissUnits =
        {
            new MainShop { Name = "Uhren Beyerle", Color = "#17191C", Kind = "desk", Frame = "#C9A24A" }, new MainShop { Name = "Confiserie Rosa", Color = "#5B2A1E", Kind = "bakery", Frame = "#F1E2C8", Awning = "#5B2A1E" }, new MainShop { Name = "Käse Kober", Color = "#E8B93A", Kind = "deli", Frame = "#2B2620", Awning = "#E8B93A" }, new MainShop { Name = "Buchhandlung Orell", Color = "#1F3F6E", Kind = "books", Frame = "#EDE9DC" }, new MainShop { Name = "Messer & Klingen", Color = "#C8202E", Kind = "parts", Frame = "#22282C" }, new MainShop { Name = "Privatbank Escher", Color = "#22303A", Kind = "desk", Frame = "#C9C2B0" },
            new MainShop { Name = "Bäckerei Hausammann", Color = "#A8743C", Kind = "bakery", Frame = "#F6EDE0", Awning = "#A8743C" }, new MainShop { Name = "Apotheke zum Turm", Color = "#2F7A55", Kind = "pharmacy", Frame = "#E4EAE4" }, new MainShop { Name = "Blumen Krämer", Color = "#8E3A6A", Kind = "flowers", Frame = "#EFE8E4", Awning = "#C97AA8" }, new MainShop { Name = "Schuhhaus Löw", Color = "#4A3424", Kind = "clothes", Frame = "#E9DFCB" }, new MainShop { Name = "Spielwaren Pastorini", Color = "#E0702A", Kind = "toys", Frame = "#F3ECDD", Awning = "#E0702A" }, new MainShop { Name = "Weinkeller Zürisee", Color = "#7A1F2B", Kind = "deli", Frame = "#2B1A10" },
            new MainShop { Name = "Restaurant Kronenhof", Color = "#1F4E3C", Kind = "diner", Frame = "#C9A24A", Awning = "#1F4E3C" }, new MainShop { Name = "Velo Zentrale", Color = "#2F6CA8", Kind = "parts", Frame = "#22282C" }, new MainShop { Name = "Coiffure Mia", Color = "#24343F", Kind = "salon", Frame = "#EDE9E0" }, new MainShop { Name = "Foto Ganz", Color = "#E8B93A", Kind = "tech", Frame = "#17191C" }, new MainShop { Name = "Bijouterie Türler", Color = "#17263F", Kind = "desk", Frame = "#C9CED6" }, new MainShop { Name = "Mode Grieder & Söhne", Color = "#1C1D20", Kind = "clothes", Frame = "#E8E4DA" },
        };
        static readonly MainShop[] AustrianUnits =
        {
            new MainShop { Name = "Hofzuckerbäcker Sacherl", Color = "#6E1F24", Kind = "bakery", Frame = "#F1E2C8", Awning = "#6E1F24" }, new MainShop { Name = "Café Zentral", Color = "#8E2F3A", Kind = "diner", Frame = "#C9A24A", Awning = "#8E2F3A" }, new MainShop { Name = "Mozartkugeln Fürst", Color = "#C8202E", Kind = "bakery", Frame = "#C9A24A", Awning = "#C8202E" }, new MainShop { Name = "Buchhandlung Freud", Color = "#2F4A3A", Kind = "books", Frame = "#EDE6D6" }, new MainShop { Name = "Trachten Lanz", Color = "#3E5A3A", Kind = "clothes", Frame = "#E9DFC6", Awning = "#3E5A3A" }, new MainShop { Name = "Geigenbau Amadé", Color = "#8A4A24", Kind = "desk", Frame = "#F0E6D0" },
            new MainShop { Name = "Apotheke zum weißen Engel", Color = "#2F7A55", Kind = "pharmacy", Frame = "#F2F4EE" }, new MainShop { Name = "Blumen Sisi", Color = "#D86A8E", Kind = "flowers", Frame = "#F4EEE8", Awning = "#E8A0B8" }, new MainShop { Name = "Weinhandlung Gumpold", Color = "#7A1F2B", Kind = "deli", Frame = "#2B1A10" }, new MainShop { Name = "Bäckerei Anker", Color = "#E0A030", Kind = "bakery", Frame = "#5B3A22", Awning = "#E0A030" }, new MainShop { Name = "Porzellan Augarten", Color = "#EDEFF2", Kind = "desk", Frame = "#1F4E8C" }, new MainShop { Name = "Schallplatten Falco", Color = "#17191C", Kind = "tech", Frame = "#C8202E" },
            new MainShop { Name = "Würstel Leo", Color = "#C8202E", Kind = "diner", Frame = "#F2C230", Awning = "#C8202E" }, new MainShop { Name = "Friseur Schani", Color = "#24343F", Kind = "salon", Frame = "#EDE9E0" }, new MainShop { Name = "Spielzeug Kasperl", Color = "#1F6CA8", Kind = "toys", Frame = "#F6EFE0", Awning = "#E8B93A" }, new MainShop { Name = "Hutmacher Mühlbauer", Color = "#4A3424", Kind = "clothes", Frame = "#E9DFCB" }, new MainShop { Name = "Bankhaus Radetz", Color = "#1B2F4A", Kind = "desk", Frame = "#C9C2B0" }, new MainShop { Name = "Naschmarkt Oliven", Color = "#5E7A3A", Kind = "deli", Frame = "#EFE8D6", Awning = "#5E7A3A" },
        };
        static readonly MainShop[] CzechUnits =
        {
            new MainShop { Name = "Trdelník U Věže", Color = "#A8743C", Kind = "bakery", Frame = "#F1E2C8", Awning = "#A8743C" }, new MainShop { Name = "Loutky Pinokio", Color = "#8E3A2A", Kind = "toys", Frame = "#E8D9B8", Awning = "#8E3A2A" }, new MainShop { Name = "Český Křišťál", Color = "#2F6CA8", Kind = "desk", Frame = "#E9EEF2" }, new MainShop { Name = "Pivnice U Kocoura", Color = "#2F5A3A", Kind = "diner", Frame = "#C9A24A", Awning = "#2F5A3A" }, new MainShop { Name = "Knihkupectví Golem", Color = "#4A3A2A", Kind = "books", Frame = "#EDE6D6" }, new MainShop { Name = "Lékárna U Jednorožce", Color = "#2F7A55", Kind = "pharmacy", Frame = "#F2F4EE" },
            new MainShop { Name = "Granát Turnov", Color = "#7A1220", Kind = "desk", Frame = "#22282C" }, new MainShop { Name = "Lahůdky Zlatý Kříž", Color = "#C8322E", Kind = "deli", Frame = "#F2ECDC", Awning = "#C8322E" }, new MainShop { Name = "Hodinářství Hanuš", Color = "#1F2F4E", Kind = "desk", Frame = "#C9A24A" }, new MainShop { Name = "Květiny Růžena", Color = "#D86A8E", Kind = "flowers", Frame = "#F4EEE8", Awning = "#D86A8E" }, new MainShop { Name = "Absinthérie", Color = "#3E7A2A", Kind = "deli", Frame = "#17191C" }, new MainShop { Name = "Kadeřnictví Libuše", Color = "#24343F", Kind = "salon", Frame = "#EDE9E0" },
            new MainShop { Name = "Obuv Baťův Syn", Color = "#C8202E", Kind = "clothes", Frame = "#F2F2EE" }, new MainShop { Name = "Gramodesky Bontón", Color = "#17191C", Kind = "tech", Frame = "#E0702A" }, new MainShop { Name = "Cukrárna Myšička", Color = "#E0A0B0", Kind = "bakery", Frame = "#F8F2EA", Awning = "#E0A0B0" }, new MainShop { Name = "Kola & Mopedy", Color = "#2F6CA8", Kind = "parts", Frame = "#22282C" }, new MainShop { Name = "Prádelna Bublina", Color = "#3F8FB0", Kind = "laundry", Frame = "#E9EDEC" }, new MainShop { Name = "Hračky Krteček", Color = "#E8B93A", Kind = "toys", Frame = "#5B3A22", Awning = "#E8B93A" },
        };
        static readonly MainShop[] HungarianUnits =
        {
            new MainShop { Name = "Pék Piroska", Color = "#B8763C", Kind = "bakery", Frame = "#F1E2C8", Awning = "#B8763C" }, new MainShop { Name = "Paprika Ház", Color = "#C8202E", Kind = "deli", Frame = "#F2E8D0", Awning = "#C8202E" }, new MainShop { Name = "Bűvös Kocka", Color = "#2F6CA8", Kind = "toys", Frame = "#E8B93A" }, new MainShop { Name = "Halász Hentes", Color = "#8E1F24", Kind = "deli", Frame = "#F4F1E8", Awning = "#8E1F24" }, new MainShop { Name = "Antikvárium Ferenc", Color = "#4A3A2A", Kind = "books", Frame = "#EDE6D6" }, new MainShop { Name = "Patika a Kígyóhoz", Color = "#2F7A55", Kind = "pharmacy", Frame = "#F2F4EE" },
            new MainShop { Name = "Kalocsai Hímzés", Color = "#C8322E", Kind = "clothes", Frame = "#F8F4EC", Awning = "#C8322E" }, new MainShop { Name = "Tokaji Pince", Color = "#C9A24A", Kind = "deli", Frame = "#2B1A10" }, new MainShop { Name = "Órásmester Kalmár", Color = "#1F2F4E", Kind = "desk", Frame = "#C9A24A" }, new MainShop { Name = "Virágbolt Ibolya", Color = "#7A4E9E", Kind = "flowers", Frame = "#F4EEE8", Awning = "#7A4E9E" }, new MainShop { Name = "Retró Rádió", Color = "#E0702A", Kind = "tech", Frame = "#17191C" }, new MainShop { Name = "Fodrászat Zsazsa", Color = "#D86A8E", Kind = "salon", Frame = "#F8F0F2" },
            new MainShop { Name = "Tisza Tornacipő", Color = "#17191C", Kind = "clothes", Frame = "#F2C230" }, new MainShop { Name = "Bakelit Pont", Color = "#8E3A2A", Kind = "tech", Frame = "#F2EFE6" }, new MainShop { Name = "Rétesbolt", Color = "#D9A84A", Kind = "bakery", Frame = "#5B2A1E", Awning = "#D9A84A" }, new MainShop { Name = "Kerékpár Köbüki", Color = "#3E9E5C", Kind = "parts", Frame = "#22282C" }, new MainShop { Name = "Mosoda Hab", Color = "#3F8FB0", Kind = "laundry", Frame = "#E9EDEC" }, new MainShop { Name = "Porcelán Rózsa", Color = "#2F6CA8", Kind = "desk", Frame = "#F4F6F8" },
        };
        static readonly MainShop[] PolishUnits =
        {
            new MainShop { Name = "Piekarnia Ziarno", Color = "#B8763C", Kind = "bakery", Frame = "#F1E2C8", Awning = "#B8763C" }, new MainShop { Name = "Pączki Babci", Color = "#C8385A", Kind = "bakery", Frame = "#F8EDE4", Awning = "#C8385A" }, new MainShop { Name = "Bursztyn Bałtyku", Color = "#D9902E", Kind = "desk", Frame = "#2A1C12" }, new MainShop { Name = "Księgarnia Prusa", Color = "#1F3A2E", Kind = "books", Frame = "#EDE6D6" }, new MainShop { Name = "Apteka Pod Łabędziem", Color = "#2F7A55", Kind = "pharmacy", Frame = "#F2F4EE" }, new MainShop { Name = "Delikatesy Ogórek", Color = "#5E8E3A", Kind = "deli", Frame = "#F2E8D0", Awning = "#5E8E3A" },
            new MainShop { Name = "Ceramika Bolek", Color = "#2F5FA8", Kind = "desk", Frame = "#F4F6F8" }, new MainShop { Name = "Winyl na Pradze", Color = "#E0507A", Kind = "tech", Frame = "#17191C" }, new MainShop { Name = "Kwiaty Zosia", Color = "#8E4E8A", Kind = "flowers", Frame = "#F4EEE8", Awning = "#8E4E8A" }, new MainShop { Name = "Zegarmistrz Tik", Color = "#1F2F4E", Kind = "desk", Frame = "#C9A24A" }, new MainShop { Name = "Folk Łowicz", Color = "#C8322E", Kind = "clothes", Frame = "#F8F4EC", Awning = "#C8322E" }, new MainShop { Name = "Fryzjer Marcel", Color = "#3E8E96", Kind = "salon", Frame = "#F2F4F4" },
            new MainShop { Name = "Zabawki Miś", Color = "#E8B93A", Kind = "toys", Frame = "#8E1F24", Awning = "#E8B93A" }, new MainShop { Name = "Rowery Wisła", Color = "#3E6E9E", Kind = "parts", Frame = "#22282C" }, new MainShop { Name = "Pralnia Bąbel", Color = "#3F8FB0", Kind = "laundry", Frame = "#E9EDEC" }, new MainShop { Name = "Neon i Lampa", Color = "#E0702A", Kind = "tech", Frame = "#1C1E22" }, new MainShop { Name = "Kapelusze Zając", Color = "#4A3A2A", Kind = "clothes", Frame = "#E8DCC4" }, new MainShop { Name = "Sery i Miody", Color = "#C98A2E", Kind = "deli", Frame = "#FBF3DC", Awning = "#C98A2E" },
        };
        static readonly MainShop[] DubaiUnits =
        {
            new MainShop { Name = "Karak & Kadak", Color = "#C98A2E", Kind = "bakery", Frame = "#4A2E1E", Awning = "#C98A2E" }, new MainShop { Name = "Oud House", Color = "#5E3A26", Kind = "desk", Frame = "#E8D8B0" }, new MainShop { Name = "Date Palace", Color = "#7A4A2A", Kind = "bakery", Frame = "#F2E4C4", Awning = "#7A4A2A" }, new MainShop { Name = "Al Reef Abayas", Color = "#17191C", Kind = "clothes", Frame = "#D9B44A" }, new MainShop { Name = "Baqala 24", Color = "#2E8E5A", Kind = "deli", Frame = "#F2F4EE", Awning = "#2E8E5A" }, new MainShop { Name = "Desert Rose Flowers", Color = "#D9487A", Kind = "flowers", Frame = "#F4EEE8", Awning = "#D9487A" },
            new MainShop { Name = "Shawarma Prince", Color = "#C8322E", Kind = "diner", Frame = "#FFF3DC", Awning = "#C8322E" }, new MainShop { Name = "Falcon Phones", Color = "#1F4E9E", Kind = "tech", Frame = "#F2F4F6" }, new MainShop { Name = "Silk Route Tailors", Color = "#2E6E7A", Kind = "clothes", Frame = "#E8DCC4" }, new MainShop { Name = "Pearl Jewelers", Color = "#C8A24A", Kind = "desk", Frame = "#5B1A1E" }, new MainShop { Name = "Marina Optics", Color = "#22303A", Kind = "tech", Frame = "#F2F4F6" }, new MainShop { Name = "Camel Toys", Color = "#E8703A", Kind = "toys", Frame = "#F6E8C8", Awning = "#E8703A" },
            new MainShop { Name = "Creek Pharmacy", Color = "#2E9A6E", Kind = "pharmacy", Frame = "#F2F4EE" }, new MainShop { Name = "Kitab Books", Color = "#3A2E4A", Kind = "books", Frame = "#EDE6D6" }, new MainShop { Name = "Golden Scissors", Color = "#8E1F2A", Kind = "salon", Frame = "#F2E8D0" }, new MainShop { Name = "White Kandura Laundry", Color = "#3F8FB0", Kind = "laundry", Frame = "#F4F6F7" }, new MainShop { Name = "Saffron Grill", Color = "#E0902A", Kind = "diner", Frame = "#5E1F1A", Awning = "#E0902A" }, new MainShop { Name = "Dune Sneakers", Color = "#2E2E34", Kind = "clothes", Frame = "#F2C230" },
        };
        static readonly MainShop[] SpainUnits =
        {
            new MainShop { Name = "Forn de Pa Mistral", Color = "#C98A3E", Kind = "bakery", Frame = "#F1E2C8", Awning = "#C98A3E" }, new MainShop { Name = "Xurreria Laietana", Color = "#8E3A24", Kind = "bakery", Frame = "#F6E8C8", Awning = "#8E3A24" }, new MainShop { Name = "Pernils Ibèrics", Color = "#8E1F24", Kind = "deli", Frame = "#2A1A12", Awning = "#8E1F24" }, new MainShop { Name = "Llibreria del Pi", Color = "#1F4A3E", Kind = "books", Frame = "#C9A24A" }, new MainShop { Name = "Espardenyes Mar", Color = "#2E7AC8", Kind = "clothes", Frame = "#F4F1E8" }, new MainShop { Name = "Farmàcia Creu Verda", Color = "#2E9A5E", Kind = "pharmacy", Frame = "#F2F4EE" },
            new MainShop { Name = "Vermuteria Tano", Color = "#C8322E", Kind = "diner", Frame = "#F2E6C8", Awning = "#C8322E" }, new MainShop { Name = "Discos Gràcia", Color = "#E0507A", Kind = "tech", Frame = "#17191C" }, new MainShop { Name = "Flors Navarro", Color = "#D86A8E", Kind = "flowers", Frame = "#F4EEE8", Awning = "#D86A8E" }, new MainShop { Name = "Rellotgeria Tic", Color = "#1F2F4E", Kind = "desk", Frame = "#C9A24A" }, new MainShop { Name = "Sabates Camper Vell", Color = "#C8202E", Kind = "clothes", Frame = "#F2EFE6" }, new MainShop { Name = "Joguines Montjuïc", Color = "#F2C230", Kind = "toys", Frame = "#2E5E8E", Awning = "#F2C230" },
            new MainShop { Name = "Bodega Sepúlveda", Color = "#6E1F2E", Kind = "deli", Frame = "#D9B87A" }, new MainShop { Name = "Perruqueria Lola", Color = "#8E4E9E", Kind = "salon", Frame = "#F4EEE8" }, new MainShop { Name = "Bicis Barceloneta", Color = "#2E9AA0", Kind = "parts", Frame = "#22282C" }, new MainShop { Name = "Bugaderia Sol", Color = "#3F8FB0", Kind = "laundry", Frame = "#E9EDEC" }, new MainShop { Name = "Guitarres Triana", Color = "#A8622E", Kind = "desk", Frame = "#3A2416" }, new MainShop { Name = "Ventalls i Mantons", Color = "#C8202E", Kind = "clothes", Frame = "#F2D48A" },
        };
        static readonly MainShop[] NorwayUnits =
        {
            new MainShop { Name = "Bakeriet på Hjørnet", Color = "#C98A3E", Kind = "bakery", Frame = "#F6E8C8", Awning = "#C98A3E" }, new MainShop { Name = "Lofoten Fiskehandel", Color = "#1F5F8E", Kind = "deli", Frame = "#F4F1E8", Awning = "#1F5F8E" }, new MainShop { Name = "Husfliden Strikk", Color = "#8E1F2A", Kind = "clothes", Frame = "#F2EFE6" }, new MainShop { Name = "Ark & Papir", Color = "#1F4A3E", Kind = "books", Frame = "#C9A24A" }, new MainShop { Name = "Apoteket Svanen", Color = "#2E9A5E", Kind = "pharmacy", Frame = "#F2F4EE" }, new MainShop { Name = "Kaffebrenner Fuglen", Color = "#5A3A24", Kind = "diner", Frame = "#F2E6C8", Awning = "#5A3A24" }, new MainShop { Name = "Ski & Spenst", Color = "#C8322E", Kind = "parts", Frame = "#F4F6F7" }, new MainShop { Name = "Blomster Fru Dahl", Color = "#D86A8E", Kind = "flowers", Frame = "#F4EEE8", Awning = "#D86A8E" }, new MainShop { Name = "Platekompaniet Nord", Color = "#22262A", Kind = "tech", Frame = "#F2C230" }, new MainShop { Name = "Frisør Bjørnstad", Color = "#3F8FB0", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Lille Leketøy", Color = "#E0702A", Kind = "toys", Frame = "#F4F1E8", Awning = "#E0702A" }, new MainShop { Name = "Brunosten", Color = "#8E5A2E", Kind = "deli", Frame = "#F6E8C8", Awning = "#8E5A2E" }, new MainShop { Name = "Friluft & Fjell", Color = "#2E5E4A", Kind = "clothes", Frame = "#E8DCC4" }, new MainShop { Name = "Vaskeri Fjordgløtt", Color = "#5E8AA8", Kind = "laundry", Frame = "#E9EDEC" }, new MainShop { Name = "Rørvik Møbler", Color = "#A8784A", Kind = "desk", Frame = "#F4F1E8" }, new MainShop { Name = "Pølsemaker Berg", Color = "#9A3226", Kind = "deli", Frame = "#F2E6C8", Awning = "#9A3226" }, new MainShop { Name = "Sykkelsmia", Color = "#2E9AA0", Kind = "parts", Frame = "#22282C" }, new MainShop { Name = "Vinhjørnet", Color = "#6E1F2E", Kind = "diner", Frame = "#D9B87A", Awning = "#6E1F2E" },
        };
        static readonly MainShop[] FinlandUnits =
        {
            new MainShop { Name = "Leipomo Aatos", Color = "#C98A3E", Kind = "bakery", Frame = "#F6E8C8", Awning = "#C98A3E" }, new MainShop { Name = "Kalakauppa Silakka", Color = "#1F5C99", Kind = "deli", Frame = "#F4F1E8", Awning = "#1F5C99" }, new MainShop { Name = "Lasi & Lumi", Color = "#2E9AA0", Kind = "desk", Frame = "#F4F6F7" }, new MainShop { Name = "Kangas Unelma", Color = "#E0402A", Kind = "clothes", Frame = "#F4F1E8" }, new MainShop { Name = "Akateeminen Kirja", Color = "#22303E", Kind = "books", Frame = "#C9A24A" }, new MainShop { Name = "Apteekki Joutsen", Color = "#2E9A5E", Kind = "pharmacy", Frame = "#F2F4EE" },
            new MainShop { Name = "Kahvila Tuuli", Color = "#5A3A24", Kind = "diner", Frame = "#F2E6C8", Awning = "#5A3A24" }, new MainShop { Name = "Puukko & Poika", Color = "#3A2A20", Kind = "parts", Frame = "#D9B87A" }, new MainShop { Name = "Kukka Aino", Color = "#D86A8E", Kind = "flowers", Frame = "#F4EEE8", Awning = "#D86A8E" }, new MainShop { Name = "Levykauppa Äx-Hard", Color = "#17191C", Kind = "tech", Frame = "#F2C230" }, new MainShop { Name = "Lelu Myyrä", Color = "#E0702A", Kind = "toys", Frame = "#F4F1E8", Awning = "#E0702A" }, new MainShop { Name = "Saunakauppa Kiuas", Color = "#8E4A2A", Kind = "desk", Frame = "#F6E8C8" },
            new MainShop { Name = "Parturi Pekka", Color = "#C8322E", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Itsepalvelupesula", Color = "#3F8FB0", Kind = "laundry", Frame = "#E9EDEC" }, new MainShop { Name = "Pyörä-Pertti", Color = "#4AA06A", Kind = "parts", Frame = "#22282C" }, new MainShop { Name = "Villasukka", Color = "#8E1F2A", Kind = "clothes", Frame = "#F2EFE6" }, new MainShop { Name = "Makkara & Sinappi", Color = "#F2C230", Kind = "deli", Frame = "#22262A", Awning = "#F2C230" }, new MainShop { Name = "Kellosepänliike Aika", Color = "#1F2F4E", Kind = "desk", Frame = "#C9A24A" },
        };
        static readonly MainShop[] CroatUnits =
        {
            new MainShop { Name = "Pekara Mlinar", Color = "#C8322E", Kind = "bakery", Frame = "#F4F1E8", Awning = "#C8322E" }, new MainShop { Name = "Kravata Croata", Color = "#22304E", Kind = "clothes", Frame = "#F4F1E8" }, new MainShop { Name = "Ljekarna", Color = "#2E9A5E", Kind = "pharmacy", Frame = "#F2F4EE" }, new MainShop { Name = "Uje, maslinovo ulje", Color = "#6E7A3A", Kind = "deli", Frame = "#F4F1E8", Awning = "#6E7A3A" }, new MainShop { Name = "Bonbonnière Kraš", Color = "#7A1F2A", Kind = "toys", Frame = "#F2E6C8", Awning = "#7A1F2A" }, new MainShop { Name = "Knjižara Algoritam", Color = "#2E4A6E", Kind = "books", Frame = "#F2E6C8", Awning = "#2E4A6E" },
            new MainShop { Name = "Koralj Zlatarna", Color = "#D9604A", Kind = "desk", Frame = "#22262A" }, new MainShop { Name = "Lavanda s Hvara", Color = "#8E7AB8", Kind = "flowers", Frame = "#F4F1E8", Awning = "#8E7AB8" }, new MainShop { Name = "Vinoteka Dingač", Color = "#5E1F2A", Kind = "deli", Frame = "#F2E2B0", Awning = "#5E1F2A" }, new MainShop { Name = "Dubrovačka soli", Color = "#3F8FB0", Kind = "deli", Frame = "#F4F1E8" }, new MainShop { Name = "Frizer Niko", Color = "#C8322E", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Lutke i Vitezovi", Color = "#E0702A", Kind = "toys", Frame = "#F4F1E8", Awning = "#E0702A" },
            new MainShop { Name = "Čipka Konavle", Color = "#A8322E", Kind = "clothes", Frame = "#F4F1E8", Awning = "#A8322E" }, new MainShop { Name = "Sladoled Peppino", Color = "#E8A0B0", Kind = "diner", Frame = "#F4F1E8", Awning = "#E8A0B0" }, new MainShop { Name = "Ribarski pribor", Color = "#1F4E8C", Kind = "parts", Frame = "#F2C230" }, new MainShop { Name = "Ploče Porporela", Color = "#22262A", Kind = "tech", Frame = "#F2C230" }, new MainShop { Name = "Arancini & Bajami", Color = "#E8902A", Kind = "bakery", Frame = "#F6E8C8", Awning = "#E8902A" }, new MainShop { Name = "Cvjećarna Oleandar", Color = "#4E9E78", Kind = "flowers", Frame = "#F4EEE8", Awning = "#4E9E78" },
        };
        static readonly MainShop[] SerbUnits =
        {
            new MainShop { Name = "Pekara Zlatni Klas", Color = "#D9A23A", Kind = "bakery", Frame = "#3A2A1E", Awning = "#D9A23A" }, new MainShop { Name = "Knjižara Delfi", Color = "#2E5E9E", Kind = "books", Frame = "#F4F1E8" }, new MainShop { Name = "Apoteka", Color = "#2E9A5E", Kind = "pharmacy", Frame = "#F2F4EE" }, new MainShop { Name = "Opanci & Šajkače", Color = "#8E3A2A", Kind = "clothes", Frame = "#F2E6C8", Awning = "#8E3A2A" }, new MainShop { Name = "Bombondžija", Color = "#C8486A", Kind = "toys", Frame = "#F6E8D8", Awning = "#C8486A" }, new MainShop { Name = "Ploče Mascom", Color = "#22262A", Kind = "tech", Frame = "#F2C230" },
            new MainShop { Name = "Zlatar Celje", Color = "#D9AE4E", Kind = "desk", Frame = "#22262A" }, new MainShop { Name = "Ajvar i Med", Color = "#A8382A", Kind = "deli", Frame = "#F2E6C8", Awning = "#A8382A" }, new MainShop { Name = "Cveće Vesna", Color = "#4E9E78", Kind = "flowers", Frame = "#F4EEE8", Awning = "#4E9E78" }, new MainShop { Name = "Patike Tref", Color = "#E0602A", Kind = "clothes", Frame = "#22262A" }, new MainShop { Name = "Berberin Mile", Color = "#A8283A", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Rakija Kuća", Color = "#4E3A7A", Kind = "deli", Frame = "#F2E2B0", Awning = "#4E3A7A" },
            new MainShop { Name = "Muzička Radnja", Color = "#7A4E2E", Kind = "tech", Frame = "#F2E6C8" }, new MainShop { Name = "Poslastičarnica Ana", Color = "#F0B8C0", Kind = "bakery", Frame = "#F4F1E8", Awning = "#F0B8C0" }, new MainShop { Name = "Šah Klub", Color = "#22262A", Kind = "books", Frame = "#F4F1E8" }, new MainShop { Name = "Auto Delovi Zastava", Color = "#1E4E8E", Kind = "parts", Frame = "#F4F1E8" }, new MainShop { Name = "Kafa Moment", Color = "#5A3A24", Kind = "diner", Frame = "#F4F1E8", Awning = "#5A3A24" }, new MainShop { Name = "Kajmak i Pršut", Color = "#E8DCC0", Kind = "deli", Frame = "#8E1F24", Awning = "#E8DCC0" },
        };
        static readonly MainShop[] RomanUnits =
        {
            new MainShop { Name = "Covrigi Matei", Color = "#C8782A", Kind = "bakery", Frame = "#3A2A1E", Awning = "#C8782A" }, new MainShop { Name = "Librăria Humanitas", Color = "#2E4E7E", Kind = "books", Frame = "#F4F1E8" }, new MainShop { Name = "Farmacia Dona", Color = "#2E9A5E", Kind = "pharmacy", Frame = "#F2F4EE" }, new MainShop { Name = "Ii și Cojoace", Color = "#A8202E", Kind = "clothes", Frame = "#F2E6C8", Awning = "#A8202E" }, new MainShop { Name = "Păpuși de Lemn", Color = "#C8486A", Kind = "toys", Frame = "#F6E8D8", Awning = "#C8486A" }, new MainShop { Name = "Discuri Electrecord", Color = "#22262A", Kind = "tech", Frame = "#F2C230" },
            new MainShop { Name = "Bijuterii Lipscani", Color = "#D9AE4E", Kind = "desk", Frame = "#22262A" }, new MainShop { Name = "Miere din Carpați", Color = "#D9922A", Kind = "deli", Frame = "#3A2A1E", Awning = "#D9922A" }, new MainShop { Name = "Florăria Trandafir", Color = "#4E9E78", Kind = "flowers", Frame = "#F4EEE8", Awning = "#4E9E78" }, new MainShop { Name = "Adidași Obor", Color = "#1F3F8E", Kind = "clothes", Frame = "#F2C230" }, new MainShop { Name = "Frizeria Nelu", Color = "#A8283A", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Țuică și Pălincă", Color = "#4E3A7A", Kind = "deli", Frame = "#F2E2B0", Awning = "#4E3A7A" },
            new MainShop { Name = "Viori Reghin", Color = "#7A4E2E", Kind = "tech", Frame = "#F2E6C8" }, new MainShop { Name = "Cofetăria Ana", Color = "#F0B8C0", Kind = "bakery", Frame = "#F4F1E8", Awning = "#F0B8C0" }, new MainShop { Name = "Anticariat Sufletu'", Color = "#5A3A24", Kind = "books", Frame = "#F2E6C8" }, new MainShop { Name = "Piese Dacia", Color = "#1E5E9E", Kind = "parts", Frame = "#F4F1E8" }, new MainShop { Name = "Cafea Origo", Color = "#3E2E26", Kind = "diner", Frame = "#F4F1E8", Awning = "#3E2E26" }, new MainShop { Name = "Brânză și Slană", Color = "#E8DCC0", Kind = "deli", Frame = "#2E5E3E", Awning = "#E8DCC0" },
        };
        static readonly MainShop[] TurkUnits =
        {
            new MainShop { Name = "Simit Dünyası", Color = "#C8782A", Kind = "bakery", Frame = "#3A2A1E", Awning = "#C8782A" }, new MainShop { Name = "Kitapçı Sahaf", Color = "#5A3A24", Kind = "books", Frame = "#F2E6C8" }, new MainShop { Name = "Eczane Yıldız", Color = "#C8202E", Kind = "pharmacy", Frame = "#F2F4EE" }, new MainShop { Name = "Deri Osman", Color = "#6E4226", Kind = "clothes", Frame = "#F2E6C8", Awning = "#6E4226" }, new MainShop { Name = "Lokumcu Hacı", Color = "#C8486A", Kind = "deli", Frame = "#F6E8D8", Awning = "#C8486A" }, new MainShop { Name = "Halıcı Mehmet", Color = "#8E1F2A", Kind = "desk", Frame = "#F2E2B0" },
            new MainShop { Name = "Kuyumcu Altın", Color = "#D9AE4E", Kind = "desk", Frame = "#22262A" }, new MainShop { Name = "Zeytin & Peynir", Color = "#5E7A3A", Kind = "deli", Frame = "#F4F1E8", Awning = "#5E7A3A" }, new MainShop { Name = "Çiçekçi Lale", Color = "#E86A9A", Kind = "flowers", Frame = "#F4EEE8", Awning = "#E86A9A" }, new MainShop { Name = "Forma Dünyası", Color = "#1F3A5E", Kind = "clothes", Frame = "#F2C230" }, new MainShop { Name = "Berber Cemal", Color = "#1F5E6E", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Türk Kahvesi", Color = "#3E2E26", Kind = "diner", Frame = "#F4F1E8", Awning = "#3E2E26" },
            new MainShop { Name = "Saz Evi", Color = "#7A4E2E", Kind = "tech", Frame = "#F2E6C8" }, new MainShop { Name = "Baklavacı Güllü", Color = "#C89A3A", Kind = "bakery", Frame = "#3A2A1E", Awning = "#C89A3A" }, new MainShop { Name = "Bakırcılar", Color = "#C0703E", Kind = "desk", Frame = "#22262A" }, new MainShop { Name = "Oto Yedek Parça", Color = "#33383C", Kind = "parts", Frame = "#F4F1E8" }, new MainShop { Name = "Oyuncak Kedi", Color = "#4E8EA8", Kind = "toys", Frame = "#F6E8D8", Awning = "#4E8EA8" }, new MainShop { Name = "Turşucu Asri", Color = "#8EA84E", Kind = "deli", Frame = "#2E5E3E", Awning = "#8EA84E" },
        };
        static readonly MainShop[] TallinnUnits =
        {
            new MainShop { Name = "Kalev Marzipan", Color = "#1E6FB8", Kind = "bakery", Frame = "#F4F1E8", Awning = "#1E6FB8" }, new MainShop { Name = "Raamatukoi", Color = "#3A2A1E", Kind = "books", Frame = "#F2E6C8" }, new MainShop { Name = "Raeapteek", Color = "#2E6E4E", Kind = "pharmacy", Frame = "#F4F1E8" }, new MainShop { Name = "Lina & Vill", Color = "#8EA8B8", Kind = "clothes", Frame = "#F4F1E8", Awning = "#8EA8B8" }, new MainShop { Name = "Merevaik", Color = "#D9902E", Kind = "desk", Frame = "#22262A" }, new MainShop { Name = "Leiburi Poiss", Color = "#C8782A", Kind = "bakery", Frame = "#3A2A1E", Awning = "#C8782A" },
            new MainShop { Name = "Lillepood Mari", Color = "#D0487A", Kind = "flowers", Frame = "#F4F1E8", Awning = "#D0487A" }, new MainShop { Name = "Käsitöö Maja", Color = "#8E1F24", Kind = "clothes", Frame = "#F2E6C8", Awning = "#8E1F24" }, new MainShop { Name = "Telefoniabi", Color = "#22262A", Kind = "tech", Frame = "#F4F1E8" }, new MainShop { Name = "Kalaturg", Color = "#2E5E7A", Kind = "deli", Frame = "#F4F1E8", Awning = "#2E5E7A" }, new MainShop { Name = "Must Kass Kohvik", Color = "#22262A", Kind = "diner", Frame = "#F2E6C8", Awning = "#22262A" }, new MainShop { Name = "Mänguasjad", Color = "#F2C230", Kind = "toys", Frame = "#22262A" },
            new MainShop { Name = "Juuksur Liis", Color = "#6E8E9A", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Jalgrattad", Color = "#33383C", Kind = "parts", Frame = "#F4F1E8" },
        };
        static readonly MainShop[] RigaUnits =
        {
            new MainShop { Name = "Laima", Color = "#C8786A", Kind = "bakery", Frame = "#F4F1E8", Awning = "#C8786A" }, new MainShop { Name = "Dzintars & Co", Color = "#D9902E", Kind = "desk", Frame = "#22262A" }, new MainShop { Name = "Aptieka Balzams", Color = "#2E6E4E", Kind = "pharmacy", Frame = "#F4F1E8" }, new MainShop { Name = "Cimdu Meistars", Color = "#8E1F2E", Kind = "clothes", Frame = "#F2E6C8", Awning = "#8E1F2E" }, new MainShop { Name = "Grāmatnīca", Color = "#3E5A6E", Kind = "books", Frame = "#F4F1E8" }, new MainShop { Name = "Rupjmaize", Color = "#5A3A24", Kind = "bakery", Frame = "#F2E6C8", Awning = "#5A3A24" },
            new MainShop { Name = "Ziedu Tirgus", Color = "#D0487A", Kind = "flowers", Frame = "#F4F1E8", Awning = "#D0487A" }, new MainShop { Name = "Jūgendstils", Color = "#8EA8A0", Kind = "desk", Frame = "#F4F1E8" }, new MainShop { Name = "Siera Bode", Color = "#F2C230", Kind = "deli", Frame = "#22262A", Awning = "#F2C230" }, new MainShop { Name = "Radio Rīga", Color = "#22262A", Kind = "tech", Frame = "#F4F1E8" }, new MainShop { Name = "Frizētava Inga", Color = "#B4884A", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Zivis no Līča", Color = "#2E5E7A", Kind = "deli", Frame = "#F4F1E8", Awning = "#2E5E7A" },
            new MainShop { Name = "Rotaļlietas", Color = "#E0702A", Kind = "toys", Frame = "#F4F1E8", Awning = "#E0702A" }, new MainShop { Name = "Velo Serviss", Color = "#33383C", Kind = "parts", Frame = "#F4F1E8" },
        };
        static readonly MainShop[] VilniusUnits =
        {
            new MainShop { Name = "Šakotis", Color = "#D9AE4E", Kind = "bakery", Frame = "#3A2A1E", Awning = "#D9AE4E" }, new MainShop { Name = "Lino Namai", Color = "#8EA890", Kind = "clothes", Frame = "#F4F1E8", Awning = "#8EA890" }, new MainShop { Name = "Knygynas", Color = "#3E4E6E", Kind = "books", Frame = "#F4F1E8" }, new MainShop { Name = "Vaistinė", Color = "#2E6E4E", Kind = "pharmacy", Frame = "#F4F1E8" }, new MainShop { Name = "Gintaro Galerija", Color = "#D9902E", Kind = "desk", Frame = "#22262A" }, new MainShop { Name = "Sūrio Džiugas", Color = "#F2C230", Kind = "deli", Frame = "#22262A", Awning = "#F2C230" },
            new MainShop { Name = "Gėlių Turgus", Color = "#D0487A", Kind = "flowers", Frame = "#F4F1E8", Awning = "#D0487A" }, new MainShop { Name = "Bitės Medus", Color = "#C89A3A", Kind = "deli", Frame = "#3A2A1E", Awning = "#C89A3A" }, new MainShop { Name = "Krepšinio Namai", Color = "#006A44", Kind = "clothes", Frame = "#F2E6C8" }, new MainShop { Name = "Kirpykla", Color = "#8E4E6E", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Angelo Kavinė", Color = "#4E3A7A", Kind = "diner", Frame = "#F4F1E8", Awning = "#4E3A7A" }, new MainShop { Name = "Vinilas", Color = "#22262A", Kind = "tech", Frame = "#F4F1E8" },
            new MainShop { Name = "Žaislai", Color = "#E0702A", Kind = "toys", Frame = "#F4F1E8", Awning = "#E0702A" }, new MainShop { Name = "Dviračiai", Color = "#33383C", Kind = "parts", Frame = "#F4F1E8" },
        };
        static readonly MainShop[] LuxembourgUnits =
        {
            new MainShop { Name = "Oberkammer", Color = "#5A3A24", Kind = "bakery", Frame = "#F2E6C8", Awning = "#5A3A24" }, new MainShop { Name = "Privatbank Weis", Color = "#22262A", Kind = "desk", Frame = "#F2E6C8" }, new MainShop { Name = "Bijouterie Kugener", Color = "#1F2F5E", Kind = "desk", Frame = "#F4F1E8" }, new MainShop { Name = "Apdikt um Eck", Color = "#2E6E4E", Kind = "pharmacy", Frame = "#F4F1E8" }, new MainShop { Name = "Bicherbuttek", Color = "#8E1F24", Kind = "books", Frame = "#F2E6C8" }, new MainShop { Name = "Mode Schmit", Color = "#6E7A8A", Kind = "clothes", Frame = "#F4F1E8", Awning = "#6E7A8A" },
            new MainShop { Name = "Blummen Nelly", Color = "#D0487A", Kind = "flowers", Frame = "#F4F1E8", Awning = "#D0487A" }, new MainShop { Name = "Wäinhaus Musel", Color = "#5E7A3A", Kind = "deli", Frame = "#F4F1E8", Awning = "#5E7A3A" }, new MainShop { Name = "Kéisbuttek", Color = "#F2C230", Kind = "deli", Frame = "#22262A", Awning = "#F2C230" }, new MainShop { Name = "Privatbank Reuter", Color = "#3E5A4A", Kind = "desk", Frame = "#F2E6C8" }, new MainShop { Name = "Coiffeur Josy", Color = "#B4884A", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Tanktourist", Color = "#C8322E", Kind = "parts", Frame = "#F4F1E8" },
            new MainShop { Name = "Spillsaachen", Color = "#00A3E0", Kind = "toys", Frame = "#F4F1E8", Awning = "#00A3E0" }, new MainShop { Name = "Handy Welt", Color = "#33383C", Kind = "tech", Frame = "#F4F1E8" },
        };
        static readonly MainShop[] BernUnits =
        {
            new MainShop { Name = "Schoggi Zytglogge", Color = "#6E3A22", Kind = "bakery", Frame = "#F2E6C8", Awning = "#6E3A22" }, new MainShop { Name = "Uhren Aeschlimann", Color = "#22262A", Kind = "desk", Frame = "#F2E6C8" }, new MainShop { Name = "Bären Apotheke", Color = "#2E6E4E", Kind = "pharmacy", Frame = "#F4F1E8" }, new MainShop { Name = "Chäsegge", Color = "#F2C230", Kind = "deli", Frame = "#22262A", Awning = "#F2C230" }, new MainShop { Name = "Buchhandlung Münster", Color = "#5A2E3A", Kind = "books", Frame = "#F2E6C8" }, new MainShop { Name = "Zibele & Co", Color = "#8E4A6E", Kind = "deli", Frame = "#F4F1E8", Awning = "#8E4A6E" },
            new MainShop { Name = "Messer Burri", Color = "#C8322E", Kind = "parts", Frame = "#F4F1E8" }, new MainShop { Name = "Blueme Rösli", Color = "#D0487A", Kind = "flowers", Frame = "#F4F1E8", Awning = "#D0487A" }, new MainShop { Name = "Lebkuchen Glatz", Color = "#A8642E", Kind = "bakery", Frame = "#3A2A1E", Awning = "#A8642E" }, new MainShop { Name = "Coiffeur Hugi", Color = "#6E8E9A", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Aarebad Mode", Color = "#4FA8A0", Kind = "clothes", Frame = "#F4F1E8", Awning = "#4FA8A0" }, new MainShop { Name = "Handy Bärn", Color = "#33383C", Kind = "tech", Frame = "#F4F1E8" },
            new MainShop { Name = "Spielwaren Franz", Color = "#E0702A", Kind = "toys", Frame = "#F4F1E8", Awning = "#E0702A" }, new MainShop { Name = "Velo Köniz", Color = "#4E5A62", Kind = "parts", Frame = "#F4F1E8" },
        };
        static readonly MainShop[] VaduzUnits =
        {
            new MainShop { Name = "Briefmarken Kaiser", Color = "#8E1F2E", Kind = "desk", Frame = "#F2E6C8" }, new MainShop { Name = "Treuhand Oehri", Color = "#22262A", Kind = "desk", Frame = "#F2E6C8" }, new MainShop { Name = "Hofapotheke", Color = "#2E6E4E", Kind = "pharmacy", Frame = "#F4F1E8" }, new MainShop { Name = "Uhren Hassler", Color = "#1F2F5E", Kind = "desk", Frame = "#F4F1E8" }, new MainShop { Name = "Metzgerei Ospelt", Color = "#C8322E", Kind = "deli", Frame = "#F4F1E8", Awning = "#C8322E" }, new MainShop { Name = "Bäckerei Wanger", Color = "#C8782A", Kind = "bakery", Frame = "#3A2A1E", Awning = "#C8782A" },
            new MainShop { Name = "Bücherwurm", Color = "#4E5A3A", Kind = "books", Frame = "#F2E6C8" }, new MainShop { Name = "Bergsport Malbun", Color = "#2E6E9A", Kind = "clothes", Frame = "#F4F1E8", Awning = "#2E6E9A" }, new MainShop { Name = "Blumen Frick", Color = "#D0487A", Kind = "flowers", Frame = "#F4F1E8", Awning = "#D0487A" }, new MainShop { Name = "Treuhand Marxer", Color = "#3E4E5E", Kind = "desk", Frame = "#F2E6C8" }, new MainShop { Name = "Coiffeur Beck", Color = "#B4884A", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Zahnlabor Museum", Color = "#8EA8B8", Kind = "desk", Frame = "#22262A" },
            new MainShop { Name = "Spielzeug Büchel", Color = "#E0702A", Kind = "toys", Frame = "#F4F1E8", Awning = "#E0702A" }, new MainShop { Name = "Handy Rhein", Color = "#33383C", Kind = "tech", Frame = "#F4F1E8" },
        };
        static readonly MainShop[] BratislavaUnits =
        {
            new MainShop { Name = "Cukráreň Kormuth", Color = "#8E4E2E", Kind = "bakery", Frame = "#F2E6C8", Awning = "#8E4E2E" }, new MainShop { Name = "Artfórum", Color = "#22262A", Kind = "books", Frame = "#F2E6C8" }, new MainShop { Name = "Lekáreň Salvátor", Color = "#2E6E4E", Kind = "pharmacy", Frame = "#F4F1E8" }, new MainShop { Name = "Modrá Keramika", Color = "#1F4E9A", Kind = "desk", Frame = "#F4F1E8", Awning = "#1F4E9A" }, new MainShop { Name = "Vinotéka Malé Karpaty", Color = "#6E1F3A", Kind = "deli", Frame = "#F2E6C8", Awning = "#6E1F3A" }, new MainShop { Name = "Folk Šaty", Color = "#C8322E", Kind = "clothes", Frame = "#F4F1E8", Awning = "#C8322E" },
            new MainShop { Name = "Kvety Zuzka", Color = "#D0487A", Kind = "flowers", Frame = "#F4F1E8", Awning = "#D0487A" }, new MainShop { Name = "Pekáreň Rožok", Color = "#C8782A", Kind = "bakery", Frame = "#3A2A1E", Awning = "#C8782A" }, new MainShop { Name = "Medovníky", Color = "#A8642E", Kind = "bakery", Frame = "#F4F1E8" }, new MainShop { Name = "Čumilov Klobúk", Color = "#6E6A5A", Kind = "clothes", Frame = "#F2E6C8" }, new MainShop { Name = "Holičstvo", Color = "#B4884A", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Mobil Servis", Color = "#33383C", Kind = "tech", Frame = "#F4F1E8" },
            new MainShop { Name = "Hračky", Color = "#F2C230", Kind = "toys", Frame = "#22262A", Awning = "#F2C230" }, new MainShop { Name = "Bicykle Dunaj", Color = "#4E5A62", Kind = "parts", Frame = "#F4F1E8" },
        };
        static readonly MainShop[] LjubljanaUnits =
        {
            new MainShop { Name = "Čebelarna", Color = "#E0A82E", Kind = "deli", Frame = "#22262A", Awning = "#E0A82E" }, new MainShop { Name = "Konzorcij", Color = "#3A4E6E", Kind = "books", Frame = "#F4F1E8" }, new MainShop { Name = "Lekarna pri Mitnici", Color = "#2E6E4E", Kind = "pharmacy", Frame = "#F4F1E8" }, new MainShop { Name = "Potica Dom", Color = "#8E4E2E", Kind = "bakery", Frame = "#F2E6C8", Awning = "#8E4E2E" }, new MainShop { Name = "Solnce", Color = "#F2EDE0", Kind = "deli", Frame = "#22262A", Awning = "#F2EDE0" }, new MainShop { Name = "Idrijska Čipka", Color = "#C8B8D8", Kind = "clothes", Frame = "#22262A", Awning = "#C8B8D8" },
            new MainShop { Name = "Cvetličarna Rožnik", Color = "#D0487A", Kind = "flowers", Frame = "#F4F1E8", Awning = "#D0487A" }, new MainShop { Name = "Zmajev Butik", Color = "#2E7A3E", Kind = "toys", Frame = "#F4F1E8", Awning = "#2E7A3E" }, new MainShop { Name = "Vinoteka Movia", Color = "#6E1F3A", Kind = "deli", Frame = "#F2E6C8" }, new MainShop { Name = "Piškotek", Color = "#C8782A", Kind = "bakery", Frame = "#3A2A1E", Awning = "#C8782A" }, new MainShop { Name = "Frizer Tina", Color = "#B4884A", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Kolesarna", Color = "#4E5A62", Kind = "parts", Frame = "#F4F1E8" },
            new MainShop { Name = "Vinilka", Color = "#22262A", Kind = "tech", Frame = "#F4F1E8" }, new MainShop { Name = "Smuči in Čevlji", Color = "#005CE5", Kind = "clothes", Frame = "#F4F1E8", Awning = "#005CE5" },
        };
        static readonly MainShop[] ZagrebUnits =
        {
            new MainShop { Name = "Kravata Croata", Color = "#8E1F2E", Kind = "clothes", Frame = "#F2E6C8", Awning = "#8E1F2E" }, new MainShop { Name = "Pekara Dubravica", Color = "#C8782A", Kind = "bakery", Frame = "#3A2A1E", Awning = "#C8782A" }, new MainShop { Name = "Ljekarna K Crnom Orlu", Color = "#2E6E4E", Kind = "pharmacy", Frame = "#F4F1E8" }, new MainShop { Name = "Knjižara Gaj", Color = "#22262A", Kind = "books", Frame = "#F2E6C8" }, new MainShop { Name = "Penkala Papirnica", Color = "#1F62A8", Kind = "desk", Frame = "#F4F1E8", Awning = "#1F62A8" }, new MainShop { Name = "Cvijeće Dolac", Color = "#D0487A", Kind = "flowers", Frame = "#F4F1E8", Awning = "#D0487A" },
            new MainShop { Name = "Licitarsko Srce", Color = "#C8202A", Kind = "toys", Frame = "#F4F1E8", Awning = "#C8202A" }, new MainShop { Name = "Vinoteka Sljeme", Color = "#6E1F3A", Kind = "deli", Frame = "#F2E6C8", Awning = "#6E1F3A" }, new MainShop { Name = "Kišobrani Cerovečki", Color = "#C8322E", Kind = "clothes", Frame = "#F4F1E8", Awning = "#C8322E" }, new MainShop { Name = "Urarstvo Lebarović", Color = "#22262A", Kind = "desk", Frame = "#F2E6C8" }, new MainShop { Name = "Frizer Marica", Color = "#B4884A", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Mobitel Servis", Color = "#33383C", Kind = "tech", Frame = "#F4F1E8" },
            new MainShop { Name = "Bicikli Sava", Color = "#4E5A62", Kind = "parts", Frame = "#F4F1E8" }, new MainShop { Name = "Sir i Vrhnje", Color = "#F4F1E8", Kind = "deli", Frame = "#22262A", Awning = "#F4F1E8" },
        };
        static readonly MainShop[] SarajevoUnits =
        {
            new MainShop { Name = "Kazandžija Alić", Color = "#8E4A2E", Kind = "desk", Frame = "#F2E6C8", Awning = "#8E4A2E" }, new MainShop { Name = "Lokum Badem", Color = "#C8487A", Kind = "bakery", Frame = "#F4F1E8", Awning = "#C8487A" }, new MainShop { Name = "Apoteka Vijećnica", Color = "#2E6E4E", Kind = "pharmacy", Frame = "#F4F1E8" }, new MainShop { Name = "Buybook", Color = "#22262A", Kind = "books", Frame = "#F2E6C8" }, new MainShop { Name = "Ćilimi Isfahan", Color = "#8E1F2E", Kind = "clothes", Frame = "#F2E6C8", Awning = "#8E1F2E" }, new MainShop { Name = "Papuče Kovač", Color = "#6E4A32", Kind = "clothes", Frame = "#F4F1E8", Awning = "#6E4A32" },
            new MainShop { Name = "Aščinica ASDŽ", Color = "#C8782A", Kind = "deli", Frame = "#3A2A1E", Awning = "#C8782A" }, new MainShop { Name = "Zlatar Sofić", Color = "#D9A82E", Kind = "desk", Frame = "#22262A" }, new MainShop { Name = "Kišobran Gazi", Color = "#1F3F8E", Kind = "clothes", Frame = "#F4F1E8", Awning = "#1F3F8E" }, new MainShop { Name = "Olimpijac Sport", Color = "#E0702A", Kind = "toys", Frame = "#F4F1E8", Awning = "#E0702A" }, new MainShop { Name = "Cvjećara Ljiljan", Color = "#F4F1E8", Kind = "flowers", Frame = "#22262A", Awning = "#F4F1E8" }, new MainShop { Name = "Berber Mujo", Color = "#B4884A", Kind = "salon", Frame = "#F4F1E8" },
            new MainShop { Name = "Mobitel BiH", Color = "#33383C", Kind = "tech", Frame = "#F4F1E8" }, new MainShop { Name = "Šah Matica", Color = "#4E5A62", Kind = "toys", Frame = "#F4F1E8" },
        };
        static readonly MainShop[] PodgoricaUnits =
        {
            new MainShop { Name = "Pekara Zeta", Color = "#C8782A", Kind = "bakery", Frame = "#3A2A1E", Awning = "#C8782A" }, new MainShop { Name = "Apoteka Morača", Color = "#2E6E4E", Kind = "pharmacy", Frame = "#F4F1E8" }, new MainShop { Name = "Knjižara Karver", Color = "#22262A", Kind = "books", Frame = "#F2E6C8" }, new MainShop { Name = "Vranac & Krstač", Color = "#6E1F3A", Kind = "deli", Frame = "#F2E6C8", Awning = "#6E1F3A" }, new MainShop { Name = "Njeguški Dućan", Color = "#8E1F24", Kind = "deli", Frame = "#F4F1E8", Awning = "#8E1F24" }, new MainShop { Name = "Moda Njegoševa", Color = "#D0487A", Kind = "clothes", Frame = "#F4F1E8", Awning = "#D0487A" },
            new MainShop { Name = "Optika Sunce", Color = "#F2C230", Kind = "desk", Frame = "#22262A", Awning = "#F2C230" }, new MainShop { Name = "Zlatara Kotor", Color = "#D9A82E", Kind = "desk", Frame = "#22262A" }, new MainShop { Name = "Ribolov Skadar", Color = "#2E6E8E", Kind = "parts", Frame = "#F4F1E8" }, new MainShop { Name = "Cvjećara Mimoza", Color = "#F2C230", Kind = "flowers", Frame = "#22262A", Awning = "#F2C230" }, new MainShop { Name = "Berbernica Vuk", Color = "#B4884A", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Mobil Centar", Color = "#33383C", Kind = "tech", Frame = "#F4F1E8" },
            new MainShop { Name = "Igračke Mede", Color = "#E0702A", Kind = "toys", Frame = "#F4F1E8", Awning = "#E0702A" }, new MainShop { Name = "Planinar Durmitor", Color = "#4E6A3A", Kind = "clothes", Frame = "#F4F1E8" },
        };
        static readonly MainShop[] TiranaUnits =
        {
            new MainShop { Name = "Furra Zgara", Color = "#C8782A", Kind = "bakery", Frame = "#3A2A1E", Awning = "#C8782A" }, new MainShop { Name = "Farmaci Shëndeti", Color = "#2E6E4E", Kind = "pharmacy", Frame = "#F4F1E8" }, new MainShop { Name = "Libraria Adrion", Color = "#22262A", Kind = "books", Frame = "#F2E6C8" }, new MainShop { Name = "Qilima Kruja", Color = "#8E1F2E", Kind = "clothes", Frame = "#F2E6C8", Awning = "#8E1F2E" }, new MainShop { Name = "Mjaltë & Fiq", Color = "#D9A82E", Kind = "deli", Frame = "#22262A", Awning = "#D9A82E" }, new MainShop { Name = "Raki Skrapar", Color = "#6E1F3A", Kind = "deli", Frame = "#F2E6C8", Awning = "#6E1F3A" },
            new MainShop { Name = "Moda Blloku", Color = "#D0487A", Kind = "clothes", Frame = "#F4F1E8", Awning = "#D0487A" }, new MainShop { Name = "Lule Drita", Color = "#E0702A", Kind = "flowers", Frame = "#F4F1E8", Awning = "#E0702A" }, new MainShop { Name = "Berber Agim", Color = "#1F4E9A", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Celular Zone", Color = "#33383C", Kind = "tech", Frame = "#F4F1E8" }, new MainShop { Name = "Lodra Pinoku", Color = "#F2C230", Kind = "toys", Frame = "#22262A", Awning = "#F2C230" }, new MainShop { Name = "Lavazh Speciale", Color = "#2E8E8E", Kind = "parts", Frame = "#F4F1E8" },
            new MainShop { Name = "Argjendari Filigran", Color = "#AEB4BA", Kind = "desk", Frame = "#22262A" }, new MainShop { Name = "Bojëra Ylber", Color = "#7A3A8E", Kind = "desk", Frame = "#F4F1E8", Awning = "#7A3A8E" },
        };
        static readonly MainShop[] SkopjeUnits =
        {
            new MainShop { Name = "Pekara Žito Luks", Color = "#C8782A", Kind = "bakery", Frame = "#3A2A1E", Awning = "#C8782A" }, new MainShop { Name = "Apteka Eurofarm", Color = "#2E6E4E", Kind = "pharmacy", Frame = "#F4F1E8" }, new MainShop { Name = "Knižarnica Ikona", Color = "#22262A", Kind = "books", Frame = "#F2E6C8" }, new MainShop { Name = "Opinčar Mitko", Color = "#8E1F2E", Kind = "clothes", Frame = "#F2E6C8", Awning = "#8E1F2E" }, new MainShop { Name = "Filigran Ohrid", Color = "#D9A82E", Kind = "desk", Frame = "#22262A" }, new MainShop { Name = "Vinoteka Tikveš", Color = "#6E1F3A", Kind = "deli", Frame = "#F2E6C8", Awning = "#6E1F3A" },
            new MainShop { Name = "Ajvar Domašen", Color = "#C8322E", Kind = "deli", Frame = "#F4F1E8", Awning = "#C8322E" }, new MainShop { Name = "Cvekjara Zora", Color = "#D0487A", Kind = "flowers", Frame = "#F4F1E8", Awning = "#D0487A" }, new MainShop { Name = "Berber Sefer", Color = "#B4884A", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Mobil Shop", Color = "#33383C", Kind = "tech", Frame = "#F4F1E8" }, new MainShop { Name = "Igrački Pinokio", Color = "#F2C230", Kind = "toys", Frame = "#22262A", Awning = "#F2C230" }, new MainShop { Name = "Ribolov Ohrid", Color = "#2E6E8E", Kind = "parts", Frame = "#F4F1E8" },
            new MainShop { Name = "Biseri Taleva", Color = "#1F3F6E", Kind = "desk", Frame = "#F4F1E8", Awning = "#1F3F6E" }, new MainShop { Name = "Moda Vardar", Color = "#E0702A", Kind = "clothes", Frame = "#F4F1E8", Awning = "#E0702A" },
        };
        static readonly MainShop[] PristinaUnits =
        {
            new MainShop { Name = "Furra Qerimi", Color = "#C8782A", Kind = "bakery", Frame = "#3A2A1E", Awning = "#C8782A" }, new MainShop { Name = "Barnatore Rex", Color = "#2E6E4E", Kind = "pharmacy", Frame = "#F4F1E8" }, new MainShop { Name = "Libraria Dukagjini", Color = "#22262A", Kind = "books", Frame = "#F2E6C8" }, new MainShop { Name = "Filigran Prizren", Color = "#AEB4BA", Kind = "desk", Frame = "#22262A" }, new MainShop { Name = "Vera Rahoveci", Color = "#6E1F3A", Kind = "deli", Frame = "#F2E6C8", Awning = "#6E1F3A" }, new MainShop { Name = "Fustane Nusesh", Color = "#F4F1E8", Kind = "clothes", Frame = "#22262A", Awning = "#F4F1E8" },
            new MainShop { Name = "Lule Drita", Color = "#D0487A", Kind = "flowers", Frame = "#F4F1E8", Awning = "#D0487A" }, new MainShop { Name = "Plisa", Color = "#F2EDE0", Kind = "clothes", Frame = "#22262A" }, new MainShop { Name = "Berberhane Arta", Color = "#1F4E9A", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Telefona Dardan", Color = "#33383C", Kind = "tech", Frame = "#F4F1E8" }, new MainShop { Name = "Lodra Yll", Color = "#F2C230", Kind = "toys", Frame = "#22262A", Awning = "#F2C230" }, new MainShop { Name = "Auto Pjese Beni", Color = "#4E5A62", Kind = "parts", Frame = "#F4F1E8" },
            new MainShop { Name = "Qumështore Sharri", Color = "#F2E6C8", Kind = "deli", Frame = "#22262A", Awning = "#F2E6C8" }, new MainShop { Name = "Studio Tattoo 08", Color = "#D8486A", Kind = "salon", Frame = "#F4F1E8" },
        };
        static readonly MainShop[] SofiaUnits =
        {
            new MainShop { Name = "Furna Zlatna", Color = "#C8782A", Kind = "bakery", Frame = "#3A2A1E", Awning = "#C8782A" }, new MainShop { Name = "Rozova Dolina", Color = "#D8486A", Kind = "salon", Frame = "#F4F1E8", Awning = "#D8486A" }, new MainShop { Name = "Apteka Sveta Sofia", Color = "#2E6E4E", Kind = "pharmacy", Frame = "#F4F1E8" }, new MainShop { Name = "Knizharnitsa Bulgarian", Color = "#22262A", Kind = "books", Frame = "#F2E6C8" }, new MainShop { Name = "Kvass & Boza", Color = "#8E5A2E", Kind = "deli", Frame = "#F4F1E8", Awning = "#8E5A2E" }, new MainShop { Name = "Vino Melnik", Color = "#6E1F3A", Kind = "deli", Frame = "#F2E6C8", Awning = "#6E1F3A" },
            new MainShop { Name = "Ikoni Troyan", Color = "#D9A82E", Kind = "desk", Frame = "#22262A" }, new MainShop { Name = "Martenitsa", Color = "#C8322E", Kind = "toys", Frame = "#F4F1E8", Awning = "#C8322E" }, new MainShop { Name = "Klek Shop", Color = "#4E5A62", Kind = "deli", Frame = "#F4F1E8" }, new MainShop { Name = "Tsvetya Lili", Color = "#D0487A", Kind = "flowers", Frame = "#F4F1E8", Awning = "#D0487A" }, new MainShop { Name = "Frizyor Vanya", Color = "#B4884A", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Telefoni BG", Color = "#33383C", Kind = "tech", Frame = "#F4F1E8" },
            new MainShop { Name = "Ski Vitosha", Color = "#2E6E9A", Kind = "clothes", Frame = "#F4F1E8", Awning = "#2E6E9A" }, new MainShop { Name = "Chasovnikar Penev", Color = "#1F3F6E", Kind = "desk", Frame = "#F2E6C8" },
        };
        static readonly MainShop[] ChisinauUnits =
        {
            new MainShop { Name = "Brutăria Franzeluța", Color = "#C8782A", Kind = "bakery", Frame = "#3A2A1E", Awning = "#C8782A" }, new MainShop { Name = "Bucuria Dulciuri", Color = "#C8322E", Kind = "bakery", Frame = "#F4F1E8", Awning = "#C8322E" }, new MainShop { Name = "Farmacia Familiei", Color = "#2E6E4E", Kind = "pharmacy", Frame = "#F4F1E8" }, new MainShop { Name = "Librăria Cartier", Color = "#22262A", Kind = "books", Frame = "#F2E6C8" }, new MainShop { Name = "Vinăria Cricova", Color = "#6E1F3A", Kind = "deli", Frame = "#F2E6C8", Awning = "#6E1F3A" }, new MainShop { Name = "Ii și Covoare", Color = "#8E1F2E", Kind = "clothes", Frame = "#F2E6C8", Awning = "#8E1F2E" },
            new MainShop { Name = "Flori Lenuța", Color = "#D0487A", Kind = "flowers", Frame = "#F4F1E8", Awning = "#D0487A" }, new MainShop { Name = "Ceasornicar Boris", Color = "#1F3F6E", Kind = "desk", Frame = "#F2E6C8" }, new MainShop { Name = "Nuci & Prune", Color = "#8E6A3E", Kind = "deli", Frame = "#F4F1E8", Awning = "#8E6A3E" }, new MainShop { Name = "Frizeria Ion", Color = "#B4884A", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Telefoane Nistru", Color = "#33383C", Kind = "tech", Frame = "#F4F1E8" }, new MainShop { Name = "Jucării Guguță", Color = "#F2C230", Kind = "toys", Frame = "#22262A", Awning = "#F2C230" },
            new MainShop { Name = "Bicicletă Codru", Color = "#2E8E5E", Kind = "parts", Frame = "#F4F1E8" }, new MainShop { Name = "Pălării Guguță", Color = "#4E5A62", Kind = "clothes", Frame = "#F4F1E8" },
        };
        static readonly MainShop[] VallettaUnits =
        {
            new MainShop { Name = "Forn San Pawl", Color = "#C8782A", Kind = "bakery", Frame = "#3A2A1E", Awning = "#C8782A" }, new MainShop { Name = "Pastizzi Ċensu", Color = "#C8202A", Kind = "bakery", Frame = "#F4F1E8", Awning = "#C8202A" }, new MainShop { Name = "Spiżerija Kbira", Color = "#2E6E4E", Kind = "pharmacy", Frame = "#F4F1E8" }, new MainShop { Name = "Il-Bizzilla", Color = "#F4F1E8", Kind = "clothes", Frame = "#22262A", Awning = "#F4F1E8" }, new MainShop { Name = "Filigree Mdina", Color = "#AEB4BA", Kind = "desk", Frame = "#22262A" }, new MainShop { Name = "Kotba Sapienzi", Color = "#22262A", Kind = "books", Frame = "#F2E6C8" },
            new MainShop { Name = "Ġbejna & Għasel", Color = "#F2C230", Kind = "deli", Frame = "#22262A", Awning = "#F2C230" }, new MainShop { Name = "Inbid Meridjana", Color = "#6E1F3A", Kind = "deli", Frame = "#F2E6C8", Awning = "#6E1F3A" }, new MainShop { Name = "Tal-Barbier", Color = "#1F4E8A", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Fjuri Rita", Color = "#D0487A", Kind = "flowers", Frame = "#F4F1E8", Awning = "#D0487A" }, new MainShop { Name = "Il-Ħabta Records", Color = "#4E3A6E", Kind = "tech", Frame = "#F4F1E8" }, new MainShop { Name = "Ġugarelli Karti", Color = "#F2C230", Kind = "toys", Frame = "#22262A", Awning = "#F2C230" },
            new MainShop { Name = "Għawwiesa Dive", Color = "#2E6E9A", Kind = "parts", Frame = "#F4F1E8" }, new MainShop { Name = "Arluġġar Zammit", Color = "#1F3F6E", Kind = "desk", Frame = "#F2E6C8" },
        };
        static readonly MainShop[] NicosiaUnits =
        {
            new MainShop { Name = "Fournos Zorpas", Color = "#C8782A", Kind = "bakery", Frame = "#3A2A1E", Awning = "#C8782A" }, new MainShop { Name = "Loukoumi Yeroskipou", Color = "#D8486A", Kind = "bakery", Frame = "#F4F1E8", Awning = "#D8486A" }, new MainShop { Name = "Farmakio Ledra", Color = "#2E6E4E", Kind = "pharmacy", Frame = "#F4F1E8" }, new MainShop { Name = "Lefkara Lace", Color = "#F4F1E8", Kind = "clothes", Frame = "#22262A", Awning = "#F4F1E8" }, new MainShop { Name = "Vivliopolio Moufflon", Color = "#22262A", Kind = "books", Frame = "#F2E6C8" }, new MainShop { Name = "Karavas Copper", Color = "#B4623E", Kind = "desk", Frame = "#F4F1E8" },
            new MainShop { Name = "Commandaria Cellar", Color = "#6E1F3A", Kind = "deli", Frame = "#F2E6C8", Awning = "#6E1F3A" }, new MainShop { Name = "Elies & Ladi", Color = "#6E8E3A", Kind = "deli", Frame = "#F4F1E8", Awning = "#6E8E3A" }, new MainShop { Name = "Berber Hasan", Color = "#1F4E9A", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Louloudia Eleni", Color = "#D0487A", Kind = "flowers", Frame = "#F4F1E8", Awning = "#D0487A" }, new MainShop { Name = "Asmaaltı Halı", Color = "#8E1F2E", Kind = "clothes", Frame = "#F2E6C8", Awning = "#8E1F2E" }, new MainShop { Name = "Kinita Shop", Color = "#33383C", Kind = "tech", Frame = "#F4F1E8" },
            new MainShop { Name = "Paichnidia Rena", Color = "#F2C230", Kind = "toys", Frame = "#22262A", Awning = "#F2C230" }, new MainShop { Name = "Podilata Nikos", Color = "#2E8E5E", Kind = "parts", Frame = "#F4F1E8" },
        };
        static readonly MainShop[] AndorraUnits =
        {
            new MainShop { Name = "Forn de la Vall", Color = "#C8782A", Kind = "bakery", Frame = "#3A2A1E", Awning = "#C8782A" }, new MainShop { Name = "Perfumeria Júlia", Color = "#D8486A", Kind = "salon", Frame = "#F4F1E8", Awning = "#D8486A" }, new MainShop { Name = "Perfumeria Gala", Color = "#6E3A8E", Kind = "salon", Frame = "#F4F1E8", Awning = "#6E3A8E" }, new MainShop { Name = "Farmàcia Escaldes", Color = "#2E6E4E", Kind = "pharmacy", Frame = "#F4F1E8" }, new MainShop { Name = "Esports Pic Negre", Color = "#1F4E9A", Kind = "clothes", Frame = "#F4F1E8", Awning = "#1F4E9A" }, new MainShop { Name = "Esquí Viladomat", Color = "#C8202A", Kind = "parts", Frame = "#F4F1E8", Awning = "#C8202A" },
            new MainShop { Name = "Rellotgeria Cellini", Color = "#22262A", Kind = "desk", Frame = "#F2E6C8" }, new MainShop { Name = "Rellotgeria Alpí", Color = "#8E6A3E", Kind = "desk", Frame = "#F4F1E8" }, new MainShop { Name = "Tecno Meritxell", Color = "#33383C", Kind = "tech", Frame = "#F4F1E8" }, new MainShop { Name = "Càmeres Riu", Color = "#2E6E8E", Kind = "tech", Frame = "#F4F1E8" }, new MainShop { Name = "Embotits Casa Pal", Color = "#8E1F2E", Kind = "deli", Frame = "#F2E6C8", Awning = "#8E1F2E" }, new MainShop { Name = "Llibreria La Puça", Color = "#4E3A2A", Kind = "books", Frame = "#F2E6C8" },
            new MainShop { Name = "Flors Neus", Color = "#D0487A", Kind = "flowers", Frame = "#F4F1E8", Awning = "#D0487A" }, new MainShop { Name = "Joguines Tió", Color = "#F2C230", Kind = "toys", Frame = "#22262A", Awning = "#F2C230" },
        };
        static readonly MainShop[] SanMarinoUnits =
        {
            new MainShop { Name = "Forno Titano", Color = "#C8782A", Kind = "bakery", Frame = "#3A2A1E", Awning = "#C8782A" }, new MainShop { Name = "Torta Tre Monti", Color = "#4A2A1E", Kind = "bakery", Frame = "#F2E6C8", Awning = "#4A2A1E" }, new MainShop { Name = "Farmacia Cailungo", Color = "#2E6E4E", Kind = "pharmacy", Frame = "#F4F1E8" }, new MainShop { Name = "Francobolli Mari", Color = "#5EA8D8", Kind = "books", Frame = "#F4F1E8", Awning = "#5EA8D8" }, new MainShop { Name = "Balestre & Spade", Color = "#4E5A62", Kind = "parts", Frame = "#F4F1E8" }, new MainShop { Name = "Monete Antiche", Color = "#D9A82E", Kind = "desk", Frame = "#22262A" },
            new MainShop { Name = "Vini Consorzio", Color = "#6E1F3A", Kind = "deli", Frame = "#F2E6C8", Awning = "#6E1F3A" }, new MainShop { Name = "Ceramiche Masi", Color = "#2E6E9A", Kind = "desk", Frame = "#F4F1E8", Awning = "#2E6E9A" }, new MainShop { Name = "Libreria Cosmo", Color = "#22262A", Kind = "books", Frame = "#F2E6C8" }, new MainShop { Name = "Barbiere Marino", Color = "#B4884A", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Fiori Agata", Color = "#D0487A", Kind = "flowers", Frame = "#F4F1E8", Awning = "#D0487A" }, new MainShop { Name = "Profumi del Monte", Color = "#6E3A8E", Kind = "salon", Frame = "#F4F1E8", Awning = "#6E3A8E" },
            new MainShop { Name = "Giocattoli Penna", Color = "#F2C230", Kind = "toys", Frame = "#22262A", Awning = "#F2C230" }, new MainShop { Name = "Pelletteria Borgo", Color = "#8E4A2E", Kind = "clothes", Frame = "#F2E6C8", Awning = "#8E4A2E" },
        };
        static readonly MainShop[] MinskUnits =
        {
            new MainShop { Name = "Bułačnaja Kravira", Color = "#C8782A", Kind = "bakery", Frame = "#3A2A1E", Awning = "#C8782A" }, new MainShop { Name = "Kamunarka Šakalad", Color = "#8E1F2E", Kind = "bakery", Frame = "#F2E6C8", Awning = "#8E1F2E" }, new MainShop { Name = "Apteka No 1", Color = "#2E6E4E", Kind = "pharmacy", Frame = "#F4F1E8" }, new MainShop { Name = "Kniharnia Łohvinaŭ", Color = "#22262A", Kind = "books", Frame = "#F2E6C8" }, new MainShop { Name = "Slavutyja Lon", Color = "#6E8EB4", Kind = "clothes", Frame = "#F4F1E8", Awning = "#6E8EB4" }, new MainShop { Name = "Miod i Trava", Color = "#F2C230", Kind = "deli", Frame = "#22262A", Awning = "#F2C230" },
            new MainShop { Name = "Syry Biełavieža", Color = "#F2E6C8", Kind = "deli", Frame = "#22262A", Awning = "#F2E6C8" }, new MainShop { Name = "Kvietki Alesia", Color = "#D0487A", Kind = "flowers", Frame = "#F4F1E8", Awning = "#D0487A" }, new MainShop { Name = "Cyrulnia Janka", Color = "#B4884A", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Traktar Shop", Color = "#C8322E", Kind = "parts", Frame = "#F4F1E8", Awning = "#C8322E" }, new MainShop { Name = "Hadzinniki Prameń", Color = "#1F3F6E", Kind = "desk", Frame = "#F2E6C8" }, new MainShop { Name = "Suviaz", Color = "#33383C", Kind = "tech", Frame = "#F4F1E8" },
            new MainShop { Name = "Cacki Zubranio", Color = "#F2C230", Kind = "toys", Frame = "#22262A", Awning = "#F2C230" }, new MainShop { Name = "Skura i Boty", Color = "#6E4A32", Kind = "clothes", Frame = "#F2E6C8", Awning = "#6E4A32" },
        };
        static readonly MainShop[] MoscowUnits =
        {
            new MainShop { Name = "Bulochnaya Filippov", Color = "#C8782A", Kind = "bakery", Frame = "#3A2A1E", Awning = "#C8782A" }, new MainShop { Name = "Konditerskaya Alyonka", Color = "#2E6EB4", Kind = "bakery", Frame = "#F4F1E8", Awning = "#2E6EB4" }, new MainShop { Name = "Apteka 36", Color = "#2E6E4E", Kind = "pharmacy", Frame = "#F4F1E8" }, new MainShop { Name = "Dom Knigi", Color = "#22262A", Kind = "books", Frame = "#F2E6C8" }, new MainShop { Name = "Matryoshka", Color = "#C8202A", Kind = "toys", Frame = "#F4F1E8", Awning = "#C8202A" }, new MainShop { Name = "Samovary Tula", Color = "#D9A82E", Kind = "desk", Frame = "#22262A" },
            new MainShop { Name = "Platki Pavlovo", Color = "#8E1F2E", Kind = "clothes", Frame = "#F2E6C8", Awning = "#8E1F2E" }, new MainShop { Name = "Ikra & Losos", Color = "#1F3F3E", Kind = "deli", Frame = "#F2E6C8", Awning = "#1F3F3E" }, new MainShop { Name = "Mёd Altaya", Color = "#F2C230", Kind = "deli", Frame = "#22262A", Awning = "#F2C230" }, new MainShop { Name = "Chay Kitay-gorod", Color = "#2E5E46", Kind = "deli", Frame = "#F4F1E8", Awning = "#2E5E46" }, new MainShop { Name = "Tsvety Vesna", Color = "#D0487A", Kind = "flowers", Frame = "#F4F1E8", Awning = "#D0487A" }, new MainShop { Name = "Parikmakher Figaro", Color = "#B4884A", Kind = "salon", Frame = "#F4F1E8" },
            new MainShop { Name = "Elektronika", Color = "#33383C", Kind = "tech", Frame = "#F4F1E8" }, new MainShop { Name = "Chasy Raketa", Color = "#1F3F6E", Kind = "desk", Frame = "#F2E6C8" }, new MainShop { Name = "Valenki & Shapki", Color = "#6E5A4A", Kind = "clothes", Frame = "#F4F1E8", Awning = "#6E5A4A" }, new MainShop { Name = "Vinil Melodiya", Color = "#4E3A6E", Kind = "tech", Frame = "#F4F1E8" },
        };
        static readonly MainShop[] KyivUnits =
        {
            new MainShop { Name = "Pekarnya Khlibnyi", Color = "#C8782A", Kind = "bakery", Frame = "#3A2A1E", Awning = "#C8782A" }, new MainShop { Name = "Kyivskyi Tort", Color = "#8E1F2E", Kind = "bakery", Frame = "#F2E6C8", Awning = "#8E1F2E" }, new MainShop { Name = "Apteka Dobroho Dnia", Color = "#2E6E4E", Kind = "pharmacy", Frame = "#F4F1E8" }, new MainShop { Name = "Knyharnia Ye", Color = "#22262A", Kind = "books", Frame = "#F2E6C8" }, new MainShop { Name = "Vyshyvanka Dim", Color = "#C8202A", Kind = "clothes", Frame = "#F4F1E8", Awning = "#C8202A" }, new MainShop { Name = "Med Karpat", Color = "#F2C230", Kind = "deli", Frame = "#22262A", Awning = "#F2C230" },
            new MainShop { Name = "Lvivska Kava", Color = "#4A2A1E", Kind = "deli", Frame = "#F2E6C8", Awning = "#4A2A1E" }, new MainShop { Name = "Shokolad Maister", Color = "#6E3A2A", Kind = "bakery", Frame = "#F2E6C8", Awning = "#6E3A2A" }, new MainShop { Name = "Kvity Olena", Color = "#D0487A", Kind = "flowers", Frame = "#F4F1E8", Awning = "#D0487A" }, new MainShop { Name = "Barbershop Kozak", Color = "#1F3F6E", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Tekhnika Volt", Color = "#33383C", Kind = "tech", Frame = "#F4F1E8" }, new MainShop { Name = "Pysanky", Color = "#E87A2E", Kind = "toys", Frame = "#F4F1E8", Awning = "#E87A2E" },
            new MainShop { Name = "Velo Dnipro", Color = "#2E8E5E", Kind = "parts", Frame = "#F4F1E8" }, new MainShop { Name = "Hodynnyk Marko", Color = "#1F4E8A", Kind = "desk", Frame = "#F2E6C8" },
        };
        static readonly MainShop[] RioUnits =
        {
            new MainShop { Name = "Padaria Ipanema", Color = "#C8782A", Kind = "bakery", Frame = "#3A2A1E", Awning = "#C8782A" }, new MainShop { Name = "Sucos do Bigode", Color = "#1F9A6E", Kind = "deli", Frame = "#22262A", Awning = "#1F9A6E" }, new MainShop { Name = "Drogaria Leblon", Color = "#C8202A", Kind = "pharmacy", Frame = "#F4F1E8" }, new MainShop { Name = "Livraria da Travessa", Color = "#22262A", Kind = "books", Frame = "#F2E6C8" }, new MainShop { Name = "Cangas da Rê", Color = "#F2B81E", Kind = "clothes", Frame = "#3A2A1E", Awning = "#F2B81E" }, new MainShop { Name = "Brigadeiro & Filhas", Color = "#6E3A2A", Kind = "bakery", Frame = "#F2E6C8", Awning = "#6E3A2A" },
            new MainShop { Name = "Café do Alto", Color = "#4A2A1E", Kind = "deli", Frame = "#F2E6C8", Awning = "#4A2A1E" }, new MainShop { Name = "Pranchas Arpoador", Color = "#2E6EB4", Kind = "parts", Frame = "#F4F1E8" }, new MainShop { Name = "Flores da Glória", Color = "#D0487A", Kind = "flowers", Frame = "#F4F1E8", Awning = "#D0487A" }, new MainShop { Name = "Salão Dona Neide", Color = "#7A2E8E", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Celular do Zé", Color = "#33383C", Kind = "tech", Frame = "#F4F1E8" }, new MainShop { Name = "Pipas e Bolas", Color = "#E8742E", Kind = "toys", Frame = "#F4F1E8", Awning = "#E8742E" },
            new MainShop { Name = "Discos Bossa", Color = "#1F4E9A", Kind = "desk", Frame = "#F4F1E8" }, new MainShop { Name = "Joias Tijuca", Color = "#0E6A6A", Kind = "desk", Frame = "#F2E6C8" },
        };
        static readonly MainShop[] VegasUnits =
        {
            new MainShop { Name = "Big Sal's Pawn & Gold", Color = "#E0A82A", Kind = "desk", Frame = "#3A2A1E" }, new MainShop { Name = "Showgirl Feathers", Color = "#D0287A", Kind = "clothes", Frame = "#F4F1E8" }, new MainShop { Name = "24 Hour Tuxedo", Color = "#22262A", Kind = "clothes", Frame = "#F2E6C8" }, new MainShop { Name = "Neon Donut", Color = "#E0508A", Kind = "bakery", Frame = "#F4F1E8", Awning = "#E0508A" }, new MainShop { Name = "Dice City Souvenirs", Color = "#C8202A", Kind = "toys", Frame = "#F4F1E8", Awning = "#C8202A" }, new MainShop { Name = "Desert Drug", Color = "#2E8E6E", Kind = "pharmacy", Frame = "#F4F1E8" },
            new MainShop { Name = "Wigs of the Stars", Color = "#7A2E8E", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Magic Emporium", Color = "#1F2E5E", Kind = "toys", Frame = "#F2E6C8", Awning = "#1F2E5E" }, new MainShop { Name = "Boots by Earl", Color = "#7A4A26", Kind = "clothes", Frame = "#F2E6C8", Awning = "#7A4A26" }, new MainShop { Name = "Jerky Junction", Color = "#8E3A1E", Kind = "deli", Frame = "#F2E6C8", Awning = "#8E3A1E" }, new MainShop { Name = "Bail Bonds Betty", Color = "#E8742E", Kind = "desk", Frame = "#3A2A1E" }, new MainShop { Name = "Slot Repair Guy", Color = "#3A5E8E", Kind = "tech", Frame = "#F4F1E8" },
            new MainShop { Name = "Cactus Flower Shop", Color = "#3E8E4E", Kind = "flowers", Frame = "#F4F1E8", Awning = "#3E8E4E" }, new MainShop { Name = "Second Chance Books", Color = "#4E3A2E", Kind = "books", Frame = "#F2E6C8" },
        };
        static readonly MainShop[] CancunUnits =
        {
            new MainShop { Name = "Joyería de Plata Taxco", Color = "#22262A", Kind = "desk", Frame = "#F4F1E8" }, new MainShop { Name = "La Casa de la Hamaca", Color = "#E8742E", Kind = "clothes", Frame = "#F4F1E8", Awning = "#E8742E" }, new MainShop { Name = "Farmacia del Caribe", Color = "#1F8E5A", Kind = "pharmacy", Frame = "#F4F1E8" }, new MainShop { Name = "Panadería La Concha", Color = "#E0508A", Kind = "bakery", Frame = "#F4F1E8", Awning = "#E0508A" }, new MainShop { Name = "Dulces de Mérida", Color = "#F2C230", Kind = "bakery", Frame = "#3A2A1E", Awning = "#F2C230" }, new MainShop { Name = "Máscaras El Santo", Color = "#1F3A9E", Kind = "toys", Frame = "#F4F1E8" },
            new MainShop { Name = "Tequilería Don Memo", Color = "#3E6E3A", Kind = "deli", Frame = "#F2E6C8" }, new MainShop { Name = "Librería Yaxché", Color = "#4E3A2E", Kind = "books", Frame = "#F2E6C8" }, new MainShop { Name = "Sombreros Chávez", Color = "#8E5A2E", Kind = "clothes", Frame = "#F2E6C8", Awning = "#8E5A2E" }, new MainShop { Name = "Peluquería Rosita", Color = "#C8286E", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Flores de Xel-Há", Color = "#4AA06A", Kind = "flowers", Frame = "#F4F1E8", Awning = "#4AA06A" }, new MainShop { Name = "Celulares Memo", Color = "#2E6EB4", Kind = "tech", Frame = "#F4F1E8" },
            new MainShop { Name = "La Michoacana", Color = "#E0287A", Kind = "bakery", Frame = "#F4F1E8", Awning = "#E0287A" }, new MainShop { Name = "Frutería Mango Loco", Color = "#F28A1E", Kind = "deli", Frame = "#3A2A1E", Awning = "#F28A1E" },
        };
        static readonly MainShop[] BangkokUnits =
        {
            new MainShop { Name = "Golden Lotus Gold", Color = "#C8202E", Kind = "desk", Frame = "#F4F1E8" }, new MainShop { Name = "Silk of Chiang Mai", Color = "#6A2E8E", Kind = "clothes", Frame = "#F4F1E8", Awning = "#6A2E8E" }, new MainShop { Name = "Tiger Balm House", Color = "#E8742E", Kind = "pharmacy", Frame = "#F4F1E8" }, new MainShop { Name = "Bao by Auntie Mei", Color = "#F2C230", Kind = "bakery", Frame = "#3A2A1E", Awning = "#F2C230" }, new MainShop { Name = "Tailor, 24 Hours", Color = "#22262A", Kind = "clothes", Frame = "#F2E6C8" }, new MainShop { Name = "Amulets & Antiques", Color = "#7A4A2A", Kind = "books", Frame = "#F2E6C8" },
            new MainShop { Name = "Foot Heaven", Color = "#2E8E9A", Kind = "salon", Frame = "#F4F1E8", Awning = "#2E8E9A" }, new MainShop { Name = "Mobile Mountain", Color = "#2E6EB4", Kind = "tech", Frame = "#F4F1E8" }, new MainShop { Name = "Orchid Lane", Color = "#C82E8E", Kind = "flowers", Frame = "#F4F1E8", Awning = "#C82E8E" }, new MainShop { Name = "Durian (No Smoking)", Color = "#6E8E2A", Kind = "deli", Frame = "#F4F1E8", Awning = "#6E8E2A" }, new MainShop { Name = "Kite & Puppet", Color = "#E0508A", Kind = "toys", Frame = "#F4F1E8" }, new MainShop { Name = "Same Same T-Shirts", Color = "#F28A1E", Kind = "clothes", Frame = "#3A2A1E", Awning = "#F28A1E" },
            new MainShop { Name = "Old Siam Tea", Color = "#3E5E3A", Kind = "deli", Frame = "#F2E6C8" }, new MainShop { Name = "Seven Days a Week", Color = "#1F8E5A", Kind = "deli", Frame = "#F4F1E8" },
        };
        static readonly MainShop[] SydneyUnits =
        {
            new MainShop { Name = "Akubra & Sons", Color = "#6E4A2E", Kind = "clothes", Frame = "#F2E6C8" }, new MainShop { Name = "Opal Fever", Color = "#1F8E9A", Kind = "desk", Frame = "#F4F1E8", Awning = "#1F8E9A" }, new MainShop { Name = "Boardriders", Color = "#22A4C4", Kind = "clothes", Frame = "#F4F1E8" }, new MainShop { Name = "The Pie Shop", Color = "#8E2A2A", Kind = "bakery", Frame = "#F2E6C8", Awning = "#8E2A2A" }, new MainShop { Name = "Slip Slop Slap", Color = "#F2C230", Kind = "pharmacy", Frame = "#3A2A1E" }, new MainShop { Name = "Wattle & Gum", Color = "#6E8E3A", Kind = "flowers", Frame = "#F4F1E8", Awning = "#6E8E3A" },
            new MainShop { Name = "Bottle-O", Color = "#2E4E8E", Kind = "deli", Frame = "#F4F1E8" }, new MainShop { Name = "Bilby Books", Color = "#7A4A2A", Kind = "books", Frame = "#F2E6C8" }, new MainShop { Name = "Barber of Balmain", Color = "#22262A", Kind = "salon", Frame = "#F2E6C8" }, new MainShop { Name = "Ugg", Color = "#C89A6A", Kind = "clothes", Frame = "#3A2A1E", Awning = "#C89A6A" }, new MainShop { Name = "Mango Season", Color = "#F28A1E", Kind = "deli", Frame = "#F4F1E8", Awning = "#F28A1E" }, new MainShop { Name = "Didge & Drum", Color = "#8E4A2E", Kind = "toys", Frame = "#F2E6C8" },
            new MainShop { Name = "Reef Phones", Color = "#2E6EB4", Kind = "tech", Frame = "#F4F1E8" }, new MainShop { Name = "Lamington Lane", Color = "#E0508A", Kind = "bakery", Frame = "#F4F1E8", Awning = "#E0508A" },
        };
        static readonly MainShop[] GreekUnits =
        {
            new MainShop { Name = "Φούρνος Αθηνά", Color = "#E8B93A", Kind = "bakery", Frame = "#F4F1E8", Awning = "#E8B93A" }, new MainShop { Name = "Σανδάλια Ποιητής", Color = "#8E5A34", Kind = "clothes", Frame = "#F4F1E8", Awning = "#8E5A34" }, new MainShop { Name = "Φαρμακείο", Color = "#2E9A5E", Kind = "pharmacy", Frame = "#F2F4EE" }, new MainShop { Name = "Λαδάς", Color = "#6E7A3A", Kind = "deli", Frame = "#F4F1E8", Awning = "#6E7A3A" }, new MainShop { Name = "Κομπολόι", Color = "#7A1F2A", Kind = "toys", Frame = "#F2E6C8", Awning = "#7A1F2A" }, new MainShop { Name = "Βιβλία Ιθάκη", Color = "#2E4A6E", Kind = "books", Frame = "#F2E6C8", Awning = "#2E4A6E" },
            new MainShop { Name = "Μπακάλικο", Color = "#C8462E", Kind = "deli", Frame = "#F4F1E8", Awning = "#C8462E" }, new MainShop { Name = "Ψιλικά", Color = "#F2C230", Kind = "deli", Frame = "#22303E" }, new MainShop { Name = "Ρεμπέτικο Δίσκοι", Color = "#22262A", Kind = "tech", Frame = "#F2C230" }, new MainShop { Name = "Κεραμικά Κέραμος", Color = "#1F5FA8", Kind = "flowers", Frame = "#F4F1E8", Awning = "#1F5FA8" }, new MainShop { Name = "Κουρείο Μάκης", Color = "#8E2A2E", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Χρυσοχοείο", Color = "#C9A24A", Kind = "desk", Frame = "#22262A" },
            new MainShop { Name = "Ανθοπωλείο", Color = "#4E9E78", Kind = "flowers", Frame = "#F4EEE8", Awning = "#4E9E78" }, new MainShop { Name = "Καθαριστήριο", Color = "#3F8FB0", Kind = "laundry", Frame = "#E9EDEC" }, new MainShop { Name = "Παγωτό Δωδώνη", Color = "#D98E9A", Kind = "diner", Frame = "#F4F1E8", Awning = "#D98E9A" }, new MainShop { Name = "Σιδηρικά", Color = "#5A5E62", Kind = "parts", Frame = "#F2C230" }, new MainShop { Name = "Μπαχάρ", Color = "#C9702A", Kind = "deli", Frame = "#F6E8C8", Awning = "#C9702A" }, new MainShop { Name = "Καφεκοπτείο", Color = "#4A2E20", Kind = "bakery", Frame = "#F2E6C8", Awning = "#4A2E20" },
        };
        static readonly MainShop[] IcelandUnits =
        {
            new MainShop { Name = "Ullarbúðin", Color = "#8E979C", Kind = "clothes", Frame = "#F4F1E8", Awning = "#8E979C" }, new MainShop { Name = "Bakarí Sunnu", Color = "#F2C230", Kind = "bakery", Frame = "#22262A", Awning = "#F2C230" }, new MainShop { Name = "Fiskbúð Kalla", Color = "#1F5C99", Kind = "deli", Frame = "#F4F1E8", Awning = "#1F5C99" }, new MainShop { Name = "Plötubúðin", Color = "#17191C", Kind = "tech", Frame = "#F2C230" }, new MainShop { Name = "Bókakaffi", Color = "#5A3A24", Kind = "books", Frame = "#F2E6C8", Awning = "#5A3A24" }, new MainShop { Name = "Apótek Vesturbæjar", Color = "#2E9A5E", Kind = "pharmacy", Frame = "#F2F4EE" },
            new MainShop { Name = "Hraun & Silfur", Color = "#33312F", Kind = "desk", Frame = "#C9CFD2" }, new MainShop { Name = "Lakkrísgerðin", Color = "#22262A", Kind = "deli", Frame = "#F4F1E8", Awning = "#22262A" }, new MainShop { Name = "Jólabúðin", Color = "#C8322E", Kind = "toys", Frame = "#F4F1E8", Awning = "#C8322E" }, new MainShop { Name = "Tröll & Álfar", Color = "#4A7A4A", Kind = "toys", Frame = "#F2E6C8" }, new MainShop { Name = "Kaffi Loki", Color = "#7A4A24", Kind = "diner", Frame = "#F4F1E8", Awning = "#7A4A24" }, new MainShop { Name = "Hárstofan", Color = "#E0702A", Kind = "salon", Frame = "#F4F1E8" },
            new MainShop { Name = "Sundföt", Color = "#2E9AA0", Kind = "clothes", Frame = "#F4F6F7" }, new MainShop { Name = "Ísbúð Huldu", Color = "#D86A8E", Kind = "deli", Frame = "#F4EEE8", Awning = "#D86A8E" }, new MainShop { Name = "Hjólaverkstæði", Color = "#4AA06A", Kind = "parts", Frame = "#22282C" }, new MainShop { Name = "Blómabúð Freyju", Color = "#8E4AA0", Kind = "flowers", Frame = "#F4EEE8", Awning = "#8E4AA0" }, new MainShop { Name = "66 Gráður", Color = "#F2792A", Kind = "clothes", Frame = "#17191C" }, new MainShop { Name = "Þvottahús", Color = "#3F8FB0", Kind = "laundry", Frame = "#E9EDEC" },
        };
        static readonly MainShop[] PortugalUnits =
        {
            new MainShop { Name = "Padaria do Bairro", Color = "#C98A3E", Kind = "bakery", Frame = "#F6E8C8", Awning = "#C98A3E" }, new MainShop { Name = "Pastelaria Alcôa Velha", Color = "#8E1F24", Kind = "bakery", Frame = "#F4EEDC", Awning = "#8E1F24" }, new MainShop { Name = "Conservas da Praia", Color = "#2E7AC8", Kind = "deli", Frame = "#F2C230", Awning = "#2E7AC8" }, new MainShop { Name = "Livraria do Largo", Color = "#1F4A3E", Kind = "books", Frame = "#C9A24A" }, new MainShop { Name = "Sapataria do Carmo", Color = "#5A3A24", Kind = "clothes", Frame = "#F2EFE6" }, new MainShop { Name = "Farmácia Estácio", Color = "#2E9A5E", Kind = "pharmacy", Frame = "#F2F4EE" },
            new MainShop { Name = "Tasca do Chico", Color = "#6E1F2E", Kind = "diner", Frame = "#F2E6C8", Awning = "#6E1F2E" }, new MainShop { Name = "Fado em Vinil", Color = "#22262A", Kind = "tech", Frame = "#F2C230" }, new MainShop { Name = "Flores da Rua", Color = "#D86A8E", Kind = "flowers", Frame = "#F4EEE8", Awning = "#D86A8E" }, new MainShop { Name = "Luvaria Ulisses", Color = "#1F2F4E", Kind = "desk", Frame = "#C9A24A" }, new MainShop { Name = "Chapelaria Azevedo", Color = "#3A3228", Kind = "clothes", Frame = "#E8DCC4" }, new MainShop { Name = "Hospital das Bonecas", Color = "#E0702A", Kind = "toys", Frame = "#F4F1E8", Awning = "#E0702A" },
            new MainShop { Name = "Garrafeira do Porto", Color = "#6E1F2E", Kind = "deli", Frame = "#D9B87A" }, new MainShop { Name = "Barbearia Campos", Color = "#C8322E", Kind = "salon", Frame = "#F4F1E8" }, new MainShop { Name = "Oficina das Bicicletas", Color = "#2E9AA0", Kind = "parts", Frame = "#22282C" }, new MainShop { Name = "Lavandaria Sol", Color = "#3F8FB0", Kind = "laundry", Frame = "#E9EDEC" }, new MainShop { Name = "Azulejos Sant'Ana", Color = "#2E5EA8", Kind = "desk", Frame = "#F4F1E8" }, new MainShop { Name = "Cortiça & Companhia", Color = "#A8784A", Kind = "clothes", Frame = "#3A2416" },
        };
        static readonly MainShop[] NewYorkUnits =
        {
            new MainShop { Name = "Sal's Slice", Color = "#C8322E", Kind = "diner", Frame = "#F2EFE6", Awning = "#C8322E" }, new MainShop { Name = "Bodega 24", Color = "#E8B21E", Kind = "deli", Frame = "#1C5E3A", Awning = "#E8B21E" }, new MainShop { Name = "Bagel Boss", Color = "#D98A2E", Kind = "bakery", Frame = "#F4E8D0", Awning = "#D98A2E" }, new MainShop { Name = "Hudson Books", Color = "#1F3A2E", Kind = "books", Frame = "#EDE6D6" }, new MainShop { Name = "Duane & Sons Drugs", Color = "#2F6EB0", Kind = "pharmacy", Frame = "#F2F4EE" }, new MainShop { Name = "Lexington Hats", Color = "#4A3A2A", Kind = "clothes", Frame = "#E8DCC4" },
            new MainShop { Name = "Knicker & Co", Color = "#F08A24", Kind = "clothes", Frame = "#1F4E9E" }, new MainShop { Name = "Vinyl Uptown", Color = "#E0507A", Kind = "tech", Frame = "#17191C" }, new MainShop { Name = "Greenmarket Flowers", Color = "#3E8E5A", Kind = "flowers", Frame = "#F4EEE8", Awning = "#3E8E5A" }, new MainShop { Name = "Mott Street Jewelers", Color = "#C9A24A", Kind = "desk", Frame = "#5B1A1E" }, new MainShop { Name = "Pastrami King", Color = "#8E1F24", Kind = "deli", Frame = "#F8EDD4", Awning = "#8E1F24" }, new MainShop { Name = "Clean Getaway Laundry", Color = "#3F8FB0", Kind = "laundry", Frame = "#E9EDEC" },
            new MainShop { Name = "Fifth Avenue Shoes", Color = "#17191C", Kind = "clothes", Frame = "#D9B44A" }, new MainShop { Name = "Kicks on Canal", Color = "#2E2E34", Kind = "clothes", Frame = "#4AE0A0" }, new MainShop { Name = "Uptown Cuts", Color = "#C8102E", Kind = "salon", Frame = "#F2F4F4" }, new MainShop { Name = "Toy District", Color = "#E0702A", Kind = "toys", Frame = "#1F4E9E", Awning = "#E0702A" }, new MainShop { Name = "Brooklyn Roasters", Color = "#5E3A26", Kind = "bakery", Frame = "#E9DCC4", Awning = "#5E3A26" }, new MainShop { Name = "Empire Cameras", Color = "#22262C", Kind = "tech", Frame = "#F2C230" },
        };
        const int OwnUnit = 42;       // from here up the table holds shops somebody runs; every third one, so the door is in the middle
        static readonly int[] euroOwn = new int[64];

        static void EuroUnits()
        {
            foreach (var (n, table) in new[] { (6, ItalyUnits), (7, SwedenUnits), (9, FranceUnits), (10, UkUnits), (12, ScotUnits), (13, IrishUnits), (14, JapanUnits), (15, DutchUnits), (16, BelgianUnits), (17, GermanUnits), (18, SwissUnits), (19, AustrianUnits), (20, CzechUnits), (21, HungarianUnits), (22, PolishUnits), (23, NewYorkUnits), (24, DubaiUnits), (25, SpainUnits), (26, PortugalUnits), (27, NorwayUnits), (28, FinlandUnits), (29, IcelandUnits), (30, GreekUnits), (31, CroatUnits), (32, SerbUnits), (33, RomanUnits), (34, TurkUnits), (35, TallinnUnits), (36, RigaUnits), (37, VilniusUnits), (38, LuxembourgUnits), (39, BernUnits), (40, VaduzUnits), (41, BratislavaUnits), (42, LjubljanaUnits), (43, ZagrebUnits), (44, SarajevoUnits), (45, PodgoricaUnits), (46, TiranaUnits), (47, SkopjeUnits), (48, PristinaUnits), (49, SofiaUnits), (50, ChisinauUnits), (51, VallettaUnits), (52, NicosiaUnits), (53, AndorraUnits), (54, SanMarinoUnits), (55, MinskUnits), (56, MoscowUnits), (57, KyivUnits), (58, RioUnits), (59, VegasUnits), (60, CancunUnits), (61, BangkokUnits), (62, SydneyUnits) })
            {
                if (MoreUnits.ContainsKey(n)) continue;
                var all = new MainShop[100]; table.CopyTo(all, 0); MoreUnits[n] = all; euroOwn[n] = 0;
            }
        }

        /// The shop table's number for somebody's own shop.
        static int OwnShop(EuroLot l)
        {
            EuroUnits(); int n = l.L.Shops; var all = MoreUnits[n];
            for (int i = OwnUnit; i < 99; i += 3) if (all[i] != null && all[i].Name == l.Sign) return n * 100 + i;
            int at = OwnUnit + euroOwn[n]++ % 19 * 3; var low = l.Sign.ToLowerInvariant();
            bool Has(params string[] w) { foreach (var x in w) if (low.Contains(x)) return true; return false; }
            string kind = Has("gelat", "bar ", "caff", "kaffe", "fika", "konditori", "limon", "bulle", "wonderen", "lanskroon", "koffie", "chocol", "wafel", "gaufre") ? "bakery" : Has("hotel", "hotell") ? "desk" : Has("moda", "design") ? "clothes" : Has("cantina", "enoteca", "bryggeri") ? "books" : "diner";
            all[at] = new MainShop { Name = l.Sign, Color = l.SignBoard, Kind = kind, Frame = n == 6 ? "#2E2018" : "#22282C", Awning = kind == "desk" ? null : l.SignBoard };
            return n * 100 + at;
        }

        // ---------- What stands along a street floor ----------

        /// S a shop, N somebody's own shop, G the gate of the house, H somebody's own gate, W a window, P plain wall.
        static List<(char what, float x0, float x1, int unit)> Street(EuroLot l, int side)
        {
            var list = new List<(char, float, float, int)>(); var s = l.L; float wide = side < 2 ? l.R.width : l.R.height; int h = l.Seed / 3 + side * 57;
            // Round a corner leave room for the corner shop's own depth.
            float lo = side >= 2 && l.On(side == 2 ? 1 : 0) ? 5 : 0, hi = wide - (side >= 2 && l.On(side == 2 ? 0 : 1) ? 5 : 0);
            int table = s.Shops * 100, many = s.Shops == 62 ? SydneyUnits.Length : s.Shops == 61 ? BangkokUnits.Length : s.Shops == 60 ? CancunUnits.Length : s.Shops == 59 ? VegasUnits.Length : s.Shops == 58 ? RioUnits.Length : s.Shops == 57 ? KyivUnits.Length : s.Shops == 56 ? MoscowUnits.Length : s.Shops == 55 ? MinskUnits.Length : s.Shops == 54 ? SanMarinoUnits.Length : s.Shops == 53 ? AndorraUnits.Length : s.Shops == 52 ? NicosiaUnits.Length : s.Shops == 51 ? VallettaUnits.Length : s.Shops == 50 ? ChisinauUnits.Length : s.Shops == 49 ? SofiaUnits.Length : s.Shops == 48 ? PristinaUnits.Length : s.Shops == 47 ? SkopjeUnits.Length : s.Shops == 46 ? TiranaUnits.Length : s.Shops == 45 ? PodgoricaUnits.Length : s.Shops == 44 ? SarajevoUnits.Length : s.Shops == 43 ? ZagrebUnits.Length : s.Shops == 42 ? LjubljanaUnits.Length : s.Shops == 41 ? BratislavaUnits.Length : s.Shops == 40 ? VaduzUnits.Length : s.Shops == 39 ? BernUnits.Length : s.Shops == 38 ? LuxembourgUnits.Length : s.Shops == 37 ? VilniusUnits.Length : s.Shops == 36 ? RigaUnits.Length : s.Shops == 35 ? TallinnUnits.Length : s.Shops == 6 ? ItalyUnits.Length : s.Shops == 9 ? FranceUnits.Length : s.Shops == 10 ? UkUnits.Length : s.Shops == 12 ? ScotUnits.Length : s.Shops == 13 ? IrishUnits.Length : s.Shops == 14 ? JapanUnits.Length : s.Shops == 15 ? DutchUnits.Length : s.Shops == 16 ? BelgianUnits.Length : s.Shops == 17 ? GermanUnits.Length : s.Shops == 18 ? SwissUnits.Length : s.Shops == 19 ? AustrianUnits.Length : s.Shops == 34 ? TurkUnits.Length : s.Shops == 33 ? RomanUnits.Length : s.Shops == 32 ? SerbUnits.Length : s.Shops == 31 ? CroatUnits.Length : s.Shops == 30 ? GreekUnits.Length : s.Shops == 29 ? IcelandUnits.Length : s.Shops == 28 ? FinlandUnits.Length : s.Shops == 27 ? NorwayUnits.Length : s.Shops == 26 ? PortugalUnits.Length : s.Shops == 25 ? SpainUnits.Length : s.Shops == 24 ? DubaiUnits.Length : s.Shops == 23 ? NewYorkUnits.Length : s.Shops == 22 ? PolishUnits.Length : s.Shops == 21 ? HungarianUnits.Length : s.Shops == 20 ? CzechUnits.Length : SwedenUnits.Length, likes = l.Closed ? 0 : s.Quiet ? 2 : s.Set == "ashlar" ? 3 : s.Noble ? 5 : 7;
            bool gate = l.SignSide == side && l.Home || l.Aloft;
            void Fill(float a, float b)
            {
                int step = 0;
                while (b - a > 0.01f)
                {
                    float w = b - a; int dice = (h * 13 + step++ * 29 + Mathf.RoundToInt(a * 3)) % 10;
                    if (w >= ShopWide && a >= lo && a + ShopWide <= hi && (dice < likes || w > 17 && dice < 8 && !l.Closed)) { list.Add(('S', a, a + ShopWide, table + (h * 5 + step * 7 + Mathf.RoundToInt(a)) % many)); a += ShopWide; }
                    else if (!gate && w >= 3) { list.Add(('G', a, a + 3, 0)); a += 3; gate = true; }
                    else if (w >= s.Cell.x + 0.05f) { float e = Mathf.Max(s.Cell.x + 0.05f, Mathf.Min(3, w)); if (w - e < 0.5f) e = w; list.Add(('W', a, a + e, 0)); a += e; }
                    else { list.Add(('P', a, b, 0)); a = b; }
                }
            }
            if (l.SignSide != side) { Fill(0, wide); return list; }
            float half = l.Home ? 1.5f : ShopWide / 2;
            Fill(0, l.SignAt - half); list.Add((l.Home ? 'H' : 'N', l.SignAt - half, l.SignAt + half, l.Home ? 0 : OwnShop(l))); Fill(l.SignAt + half, wide);
            return list;
        }

        /// How the windows of a side are laid out, and where in the endless row of rooms it starts.
        static void EuroBays(EuroLot l, int side, float wide, out int n, out float pier, out int c0, out int f0)
        {
            var c = l.L.Cell; n = Mathf.Max(0, Mathf.FloorToInt((wide - 0.7f) / c.x)); pier = (wide - n * c.x) / 2;
            int room = Mathf.Max(1, Mathf.FloorToInt((126 - wide) / c.x)); c0 = (l.Seed / 5 + side * 11) % room; f0 = (l.Seed / 11 + side * 3) % 24;
        }

        static void EuroWall(Kit k, EuroLot l, Side e, float x0, float x1, float y0, float y1, int zone, float u, float v, float o = 0) => e.Wall(k, l.L.Wall, x0, x1, y0, y1, o, l.Id * 128 + u, zone * 256 + v);
        static void EuroPlain(Kit k, EuroLot l, Side e, float x0, float x1, float y0, float y1, float o = 0) => EuroWall(k, l, e, x0, x1, y0, y1, 1, x0 + 1, y0 - l.Y + 2, o);

        /// A side with a neighbor against it: what shows over the neighbor's roof, and the ends that stick out past it.
        static void EuroShared(Kit k, EuroLot l, Side e, int i, float y0, float top)
        {
            float over = Mathf.Clamp(y0 + l.Next[i] - 0.4f, y0, top); EuroPlain(k, l, e, 0, e.Wide, over, top);
            if (l.From[i] > 0.05f) EuroPlain(k, l, e, 0, l.From[i], y0 - l.Deep, over);
            if (l.To[i] < e.Wide - 0.05f) EuroPlain(k, l, e, l.To[i], e.Wide, y0 - l.Deep, over);
        }

        static Side EuroSide(EuroLot l, int i) => new Side(l.R, i);

        /// A flat piece at any slant, its pattern running level along it and true up it.
        static void Lay(Kit k, Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            var n = Vector3.Cross(b - a, d - a); if (n.sqrMagnitude < 1e-8f) n = Vector3.Cross(c - b, a - b); n.Normalize();
            var u = Mathf.Abs(n.y) > 0.98f ? Vector3.right : Vector3.Cross(n, Vector3.up).normalized; var v = Vector3.Cross(u, n);
            Vector2 T(Vector3 p) => new Vector2(Vector3.Dot(p, u), Vector3.Dot(p, v)) / 2;
            k.Quad(m, a, b, c, d, T(a), T(b), T(c), T(d));
        }

        /// Four slopes to a ridge, over a footprint of either shape, with the underside of its eaves.
        static void EuroHip(Kit k, Material m, Rect r, float y, float rise, float over)
        {
            float x0 = r.xMin - over, x1 = r.xMax + over, z0 = r.yMin - over, z1 = r.yMax + over, w = x1 - x0, d = z1 - z0; bool along = w >= d;
            var a = V(x0, y, z0); var b = V(x1, y, z0); var c = V(x1, y, z1); var e = V(x0, y, z1);
            var t0 = along ? V(x0 + d / 2, y + rise, r.center.y) : V(r.center.x, y + rise, z0 + w / 2); var t1 = along ? V(x1 - d / 2, y + rise, r.center.y) : V(r.center.x, y + rise, z1 - w / 2);
            if (along) { Lay(k, m, a, t0, t1, b); Lay(k, m, c, t1, t0, e); Lay(k, m, e, t0, t0, a); Lay(k, m, b, t1, t1, c); }
            else { Lay(k, m, e, t1, t0, a); Lay(k, m, b, t0, t1, c); Lay(k, m, a, t0, t0, b); Lay(k, m, c, t1, t1, e); }
            k.Quad(m, a, b, c, e, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
        }

        static void EuroBelt(Kit k, Material m, Rect r, float y0, float y1, float reach) => Belt(k, m, r, y0, y1, reach);

        // ---------- The body ----------

        static void EuroBody(EuroBlock b, EuroLot l)
        {
            var s = EuroLookOf(l.L.Name); var k = b.K; float y0 = l.Y, foot = y0 + EuroFoot, top = y0 + l.Tall; var roof = l.Roof ?? s.Roof;
            for (int i = 0; i < 4; i++)
            {
                var e = EuroSide(l, i);
                if (!l.On(i) && (l.Joined & (1 << i)) != 0) { EuroShared(k, l, e, i, y0, top); continue; }
                EuroBays(l, i, e.Wide, out int n, out float pier, out int c0, out int f0);
                if (l.Floors > 1)
                {
                    if (n > 0) EuroWall(k, l, e, pier, e.Wide - pier, foot, top, 0, c0 * s.Cell.x, f0 * s.Cell.y);
                    EuroPlain(k, l, e, 0, n > 0 ? pier : e.Wide, foot, top); if (n > 0) EuroPlain(k, l, e, e.Wide - pier, e.Wide, foot, top);
                }
                if (!l.On(i)) { EuroPlain(k, l, e, 0, e.Wide, y0 - l.Deep, foot); continue; }
                var f = b.Faces.Find(q => q.Side == i);
                var lo = b.At + e.P(0, y0); var hi = b.At + e.P(e.Wide, top);
                if (f == null) { f = new EuroFace { Side = i, Area = new Bounds(lo, Vector3.zero) }; b.Faces.Add(f); }
                f.Area.Encapsulate(lo); f.Area.Encapsulate(hi); f.Lots.Add(l);
                StreetFloor(b, f, l, s, e, i);
            }
            // The ledge over the street floor and the cornice under the roof.
            if (l.Floors > 1) { EuroBelt(k, s.Stone, l.R, foot - 0.26f, foot - 0.06f, 0.1f); EuroBelt(k, s.Stone, l.R, foot - 0.06f, foot, 0.17f); }
            if (l.Top != EuroTop.GableOut) { EuroBelt(k, s.Stone, l.R, top - 0.5f, top - 0.3f, 0.09f); EuroBelt(k, s.Stone, l.R, top - 0.3f, top - 0.08f, 0.24f); EuroBelt(k, s.Stone, l.R, top - 0.08f, top + 0.04f, 0.4f); }
            else EuroBelt(k, s.Stone, l.R, top - 0.16f, top, 0.12f);
            EuroRoof(k, l, s, roof, top);
            var r0 = l.R; if (Mathf.Abs(l.Y) < 0.5f) ShadeFoot(k, r0);
        }

        static void EuroChimney(Kit k, EuroLot l, Vector3 at, float high, bool north)
        {
            // Where nobody ever lit a fire: a cooling unit with its fan and pipes, now and then a white water tank or a dish.
            if (l.L.Shops == 24)
            {
                var tin = Pt("#D8DADA", 0.3f); var dark = Pt("#2B2F33", 0.2f); float b = at.y + high - 1.1f; var o = V(at.x, b, at.z); k.Block(tin, V(at.x, at.y - 0.2f, at.z), V(1.1f, high - 0.9f, 0.7f)); k.Box(tin, o + V(0, 0.45f, 0), V(1.5f, 0.9f, 0.8f), 0, 0.5f); foreach (float x in new[] { -0.36f, 0.36f }) k.Cyl(dark, o + V(x, 0.9f, 0), 0.3f, 0.05f, 10); for (int i = 0; i < 4; i++) k.Box(dark, o + V(0, 0.18f + i * 0.17f, -0.41f), V(1.3f, 0.06f, 0.02f), 0, 1);
                if (l.Seed % 3 == 0) { k.Cyl(Pt("#F2F2EE", 0.3f), o + V(1.7f, -0.3f, 0.4f), 0.6f, 1.5f, 12); k.Cyl(dark, o + V(1.7f, 1.2f, 0.4f), 0.2f, 0.08f, 8); } else if (l.Seed % 3 == 1) { k.Cyl(dark, o + V(-1.3f, -0.4f, 0), 0.04f, 1.2f, 5); k.Tube(Pt("#E4E6E6", 0.3f), o + V(-1.3f, 0.8f, 0), o + V(-1.45f, 0.95f, -0.2f), 0.5f, 12, true, 0.56f); }
                return;
            }
            var body = l.L.Set == "stucco" && !north ? l.L.Paint(l.Id) : Sf("brick", "#94553F", 1.6f); var cap = Sf("concrete", "#B9AE9C"); var clay = Pt("#B0603E", 0.15f);
            k.Block(body, at, V(0.62f, high, 0.95f)); k.Box(cap, at + V(0, high + 0.05f, 0), V(0.78f, 0.1f, 1.1f), 0, 0.5f, true, true);
            foreach (float z in new[] { -0.24f, 0.24f }) k.Cyl(clay, at + V(0, high + 0.1f, z), 0.12f, 0.36f, 7, true, 0.5f, 0.09f);
            if (!north) { k.Box(clay, at + V(0, high + 0.62f, 0), V(0.8f, 0.05f, 1.05f), Quaternion.Euler(0, 0, 8), Vector2.one * 0.5f, true, true); }
        }

        static void EuroRoof(Kit k, EuroLot l, EuroLook s, Material roof, float y)
        {
            var r = l.R; int h = l.Seed; float w = r.width, d = r.height, small = Mathf.Min(w, d); bool north = s.Shops == 7; var c = r.center; var iron = Pt("#3A3E42", 0.4f);
            switch (l.Top)
            {
                case EuroTop.Tiles:
                {
                    float rise = small * 0.2f; EuroHip(k, roof, r, y + 0.04f, rise, 0.55f);
                    float t = 0.28f; bool along = w >= d;
                    EuroChimney(k, l, V(c.x + (along ? w * t : 0.8f), y + rise * 0.45f, c.y + (along ? 0.8f : d * t)), 1.5f, north);
                    if (h % 2 == 0) EuroChimney(k, l, V(c.x - (along ? w * t : -0.8f), y + rise * 0.4f, c.y - (along ? 1.1f : d * t)), 1.4f, north);
                    if (h % 3 == 0 && small > 9)
                    {
                        // A little rooftop room with its own roof.
                        var a = new Rect(c.x - 2.1f, c.y - 1.7f, 4.2f, 3.4f); for (int i = 0; i < 4; i++) { var e = new Side(a, i); EuroPlain(k, l, e, 0, e.Wide, y + rise * 0.3f, y + rise + 2.0f); if (e.Wide > 3.5f) EuroWall(k, l, e, 0.6f, 0.6f + s.Cell.x, y + rise + 0.1f - s.Win.y, y + rise + 1.95f, 0, (h % 9) * s.Cell.x, (h % 7) * s.Floor, 0.02f); }
                        EuroHip(k, roof, a, y + rise + 2.0f, 0.7f, 0.35f);
                    }
                    Aerial(k, V(c.x - (along ? w * 0.12f : 0.2f), y + rise * 0.8f, c.y - (along ? 0.2f : d * 0.12f)), h);
                    break;
                }
                case EuroTop.Gable:
                {
                    bool along = w >= d; float rise = small * 0.24f; EuroGable(k, l, roof, r, y + 0.04f, rise, along, 0.45f);
                    EuroChimney(k, l, V(c.x + (along ? w * 0.3f : 0.6f), y + rise * 0.6f, c.y + (along ? 0.6f : d * 0.3f)), 1.5f, north);
                    break;
                }
                case EuroTop.Terrace:
                {
                    k.Ground(Sf("tile", north ? "#9A9A96" : s.Shops == 30 ? "#E4E0D4" : "#C08A66"), Inset(r, 0.2f), y + 0.06f);
                    for (int i = 0; i < 4; i++) { var e = new Side(r, i); e.Box(k, s.Paint(l.Id), 0, e.Wide, y, y + 0.95f, 0, 0.24f); e.Box(k, s.Stone, -0.04f, e.Wide + 0.04f, y + 0.95f, y + 1.05f, 0.06f, 0.3f); }
                    // Stairs up, a pergola with vines, lemon pots, a table.
                    var hut = new Rect(c.x - w * 0.3f - 1.3f, c.y - 1.3f, 2.6f, 2.6f); for (int i = 0; i < 4; i++) { var e = new Side(hut, i); EuroPlain(k, l, e, 0, e.Wide, y, y + 2.5f); } EuroHip(k, roof, hut, y + 2.5f, 0.6f, 0.3f);
                    k.Box(Pt("#4B3A2A", 0.3f), V(hut.xMax + 0.02f, y + 1.05f, c.y), V(0.06f, 2.0f, 0.9f));
                    var wood = Sf("timber", "#7A5A3C"); var leaf = Pt("#4F7A3A", 0.1f); var leaf2 = Pt("#6A9447", 0.1f); var p = V(c.x + w * 0.14f, y + 0.06f, c.y);
                    foreach (int e in new[] { -1, 1 }) { foreach (int f in new[] { -1, 1 }) k.Block(wood, p + V(e * 1.7f, 0, f * 1.4f), V(0.12f, 2.35f, 0.12f)); k.Box(wood, p + V(0, 2.4f, e * 1.4f), V(4.0f, 0.12f, 0.1f), 0, 0.5f, true, true); }
                    for (int i = 0; i < 8; i++) k.Box(wood, p + V(-1.75f + i * 0.5f, 2.49f, 0), V(0.06f, 0.08f, 3.4f), 0, 0.5f, true, true);
                    for (int i = 0; i < 9; i++) k.Dome(i % 2 == 0 ? leaf : leaf2, p + V(-1.6f + i % 5 * 0.8f, 2.46f, -1.1f + i / 3 * 0.9f), 0.62f, 0.3f, 7, 2);
                    k.Cyl(Pt("#EDE6D8"), p + V(0, 0, 0), 0.05f, 0.72f, 6); k.Cyl(wood, p + V(0, 0.72f, 0), 0.6f, 0.05f, 12);
                    for (int i = 0; i < 5; i++) { float x = Mathf.Lerp(r.xMin + 0.8f, r.xMax - 0.8f, i / 4f); LemonPot(k, V(x, y + 0.06f, (i % 2 == 0 ? r.yMin + 0.75f : r.yMax - 0.75f)), (h + i) % 3 != 0); }
                    Aerial(k, V(hut.center.x, y + 2.9f, c.y), h);
                    break;
                }
                case EuroTop.Mansard:
                {
                    // Steep tin, dormers over the bays, a flat top.
                    const float tall = 3.1f; float inset = Mathf.Min(1.5f, small * 0.18f); var up = Inset(r, inset); var lo = Inset(r, -0.18f); float yy = y + 0.04f;
                    Vector3 A(Rect q, int i, float h1) => V(i == 0 || i == 3 ? q.xMin : q.xMax, h1, i < 2 ? q.yMin : q.yMax);
                    for (int i = 0; i < 4; i++) Lay(k, roof, A(lo, i, yy), A(up, i, yy + tall), A(up, (i + 1) % 4, yy + tall), A(lo, (i + 1) % 4, yy));
                    EuroHip(k, roof, up, yy + tall, small * 0.06f, 0.12f);
                    var trim = s.Paint(l.Id);
                    for (int i = 0; i < 4; i++)
                    {
                        if (!l.On(i)) continue;
                        var e = EuroSide(l, i); EuroBays(l, i, e.Wide, out int n, out float pier, out _, out int f0);
                        for (int j = n > 4 ? 1 : 0; j < n; j += 2)
                        {
                            float x0 = pier + j * s.Cell.x + 0.42f, x1 = pier + (j + 1) * s.Cell.x - 0.42f, dy = yy + 0.25f, dh = 2.15f, into = 0.32f, back = inset + 0.1f;
                            // The window is a piece of the same wall, cut to one bay.
                            EuroWall(k, l, e, x0, x1, dy, dy + dh, 0, (j + i * 3) * s.Cell.x + 0.42f, (f0 + 5) * s.Cell.y + 0.55f, -into);
                            Vector3 p0 = e.P(x0, dy, -into), p1 = e.P(x0, dy + dh, -into), q0 = e.P(x0, dy + dh, -back), q1 = e.P(x0, dy, -back);
                            var side = e.Right * (x1 - x0); Lay(k, trim, q1, q0, p1, p0); Lay(k, trim, p0 + side, p1 + side, q0 + side, q1 + side);
                            var ridge = e.P((x0 + x1) / 2, dy + dh + 0.42f, -into + 0.12f); var rb = e.P((x0 + x1) / 2, dy + dh + 0.42f, -back - 0.5f); var o = e.Out * 0.12f; var l0 = p1 + o - e.Right * 0.12f; var l1 = p1 + side + o + e.Right * 0.12f;
                            k.Tri(s.Stone, l0, ridge, l1, Vector2.zero, Vector2.up, Vector2.right);
                            Lay(k, roof, q0 - e.Right * 0.12f, rb, ridge, l0); Lay(k, roof, l1, ridge, rb, q0 + side + e.Right * 0.12f);
                            e.Box(k, s.Stone, x0 - 0.05f, x1 + 0.05f, dy - 0.1f, dy, -into + 0.12f, into + 0.02f);
                        }
                    }
                    for (int i = 0; i < 2; i++) EuroChimney(k, l, V(c.x + (i == 0 ? -1 : 1) * w * 0.27f, yy + tall - 0.1f, c.y + (i == 0 ? 0.7f : -0.7f)), 1.6f, true);
                    // A round corner turret under a copper dome on some corners.
                    if (h % 3 == 0) for (int q = 0; q < 4; q++)
                    {
                        int sx = q % 2 == 0 ? 2 : 3, sz = q < 2 ? 0 : 1; if (!l.On(sx) || !l.On(sz)) continue;
                        var at = V(sx == 2 ? r.xMin + 0.5f : r.xMax - 0.5f, 0, sz == 0 ? r.yMin + 0.5f : r.yMax - 0.5f); float t0 = l.Y + EuroFoot + 0.3f, rad = 1.75f; const int sides = 12;
                        for (int a = 0; a < sides; a++)
                        {
                            float a0 = a * Mathf.PI * 2 / sides, a1 = (a + 1) * Mathf.PI * 2 / sides; Vector3 d0 = V(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * rad, d1 = V(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * rad; float len = (d1 - d0).magnitude;
                            // Every other panel shows one narrow slice of a window bay.
                            float u0 = a % 2 == 0 ? l.Id * 128 + (a + 2) * s.Cell.x + (s.Cell.x - len) / 2 : l.Id * 128 + a, v0 = a % 2 == 0 ? (l.Seed / 11 % 24) * s.Cell.y + 0.3f : 256 + t0 - l.Y;
                            k.Quad(s.Wall, at + d0 + Vector3.up * t0, at + d0 + Vector3.up * (y + 0.9f), at + d1 + Vector3.up * (y + 0.9f), at + d1 + Vector3.up * t0, new Vector2(u0, v0) / 2, new Vector2(u0, v0 + y + 0.9f - t0) / 2, new Vector2(u0 + len, v0 + y + 0.9f - t0) / 2, new Vector2(u0 + len, v0) / 2);
                        }
                        k.Cyl(s.Stone, at + Vector3.up * (t0 - 1.1f), 0.25f, 1.1f, sides, false, 0.5f, rad); k.Cyl(s.Stone, at + Vector3.up * (y + 0.9f), rad + 0.2f, 0.25f, sides); k.Dome(roof, at + Vector3.up * (y + 1.15f), rad + 0.08f, 2.3f, sides, 4);
                        k.Cyl(roof, at + Vector3.up * (y + 3.35f), 0.3f, 0.7f, 8); k.Cyl(iron, at + Vector3.up * (y + 4.05f), 0.05f, 1.6f, 5, true, 0.5f, 0.015f); k.Dome(Pt("#D9B24A", 0.8f), at + Vector3.up * (y + 5.6f), 0.12f, 0.2f, 7, 2);
                        break;
                    }
                    break;
                }
                case EuroTop.GableOut:
                {
                    // Ridge running back from the lane; the front carries its own shaped gable.
                    int front = l.On(0) ? 0 : l.On(1) ? 1 : l.On(2) ? 2 : 3; for (int i = 0; i < 4; i++) if (l.On(i) && EuroSide(l, i).Wide < EuroSide(l, front).Wide - 1) front = i;
                    var e = EuroSide(l, front); float half = e.Wide / 2, rise = Mathf.Min(half * 1.15f, 4.6f); int kind = h % 4; bool ridgeX = front >= 2;
                    EuroGable(k, l, roof, r, y, rise, ridgeX, 0.1f);
                    // How high the gable stands at t (0 the edge, 1 the middle).
                    float G(float t) => kind == 0 ? rise * t : kind == 1 ? rise * Mathf.Min(1, (Mathf.Floor(t * 4) + 1) / 4f) + 0.25f : kind == 2 ? rise * (t < 0.3f ? 0.25f + t : t < 0.75f ? 0.55f + 0.35f * Mathf.Sin((t - 0.3f) / 0.45f * Mathf.PI / 2) : 1.05f) : rise * (t < 0.2f ? 0.3f : 0.3f + 0.75f * Mathf.Sin((t - 0.2f) / 0.8f * Mathf.PI / 2));
                    int cuts = kind == 0 ? 2 : kind == 1 ? 8 : 16; const float thick = 0.32f; float proud = 0.04f;
                    for (int j = 0; j < cuts; j++)
                    {
                        float x0 = e.Wide * j / cuts, x1 = e.Wide * (j + 1) / cuts, inside = 0.001f; float T(float x) => 1 - Mathf.Abs(x - half) / half;
                        float g0 = G(T(x0 + (kind == 1 ? inside : 0))), g1 = G(T(x1 - (kind == 1 ? inside : 0))); if (kind == 1) { g0 = g1 = G(Mathf.Min(0.999f, T((x0 + x1) / 2))); }
                        Vector2 U(float x, float g) => new Vector2(l.Id * 128 + 1 + x, 256 + 40 + g) / 2;
                        k.Quad(s.Wall, e.P(x0, y, proud), e.P(x0, y + g0, proud), e.P(x1, y + g1, proud), e.P(x1, y, proud), U(x0, 0), U(x0, g0), U(x1, g1), U(x1, 0));
                        k.Quad(s.Paint(l.Id), e.P(x1, y, -thick), e.P(x1, y + g1, -thick), e.P(x0, y + g0, -thick), e.P(x0, y, -thick), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                        // The stone edge along the top, and the risers of the steps.
                        Vector3 m0 = e.P(x0, y + g0 + 0.04f, (proud - thick) / 2), m1 = e.P(x1, y + g1 + 0.04f, (proud - thick) / 2); var dir = m1 - m0;
                        k.Box(s.Stone, (m0 + m1) / 2, V(dir.magnitude + 0.06f, 0.1f, thick + 0.16f), Quaternion.LookRotation(-e.Out, Vector3.Cross(-e.Out, dir.normalized)), Vector2.one * 0.5f, true, true);
                        if (kind == 1 && j + 1 < cuts) { float g2 = G(Mathf.Min(0.999f, T(x1 + (x1 - x0) / 2))); float a = Mathf.Min(g1, g2), z = Mathf.Max(g1, g2); if (z - a > 0.05f) k.Box(s.Paint(l.Id), e.P(x1, y + (a + z) / 2, (proud - thick) / 2), V(0.02f, z - a, thick), e.Turn, Vector2.one * 0.5f); }
                    }
                    // Loft windows and the hoist beam.
                    float gx = half - s.Cell.x / 2; EuroWall(k, l, e, gx + 0.2f, gx + s.Cell.x - 0.2f, y + 0.15f, y + 2.2f, 0, (h % 9 + 3) * s.Cell.x + 0.2f, (h % 13) * s.Floor + 0.55f, proud + 0.015f);
                    if (h % 3 == 0 && kind != 1) k.Box(Sf("timber", "#4E3A2A"), e.P(half, y + rise * 0.86f, 0.5f), V(0.16f, 0.2f, 1.1f), e.Turn, Vector2.one * 0.5f, true, true);
                    var back = ridgeX ? V(r.center.x, 0, r.center.y + (h % 2 == 0 ? 0.5f : -0.5f)) : V(r.center.x + (h % 2 == 0 ? 0.5f : -0.5f), 0, r.center.y); EuroChimney(k, l, back + Vector3.up * (y + rise * 0.7f), 1.7f, true);
                    break;
                }
                case EuroTop.Low:
                {
                    // A stone balustrade with the roof just showing behind it.
                    EuroHip(k, roof, Inset(r, 0.9f), y, small * 0.13f, 0.1f);
                    for (int i = 0; i < 4; i++)
                    {
                        var e = new Side(r, i); e.Box(k, s.Stone, 0, e.Wide, y, y + 0.22f, 0.06f, 0.4f); e.Box(k, s.Stone, -0.05f, e.Wide + 0.05f, y + 0.92f, y + 1.06f, 0.1f, 0.42f);
                        if (!l.On(i)) { e.Box(k, s.Stone, 0, e.Wide, y + 0.22f, y + 0.92f, 0, 0.3f); continue; }
                        int posts = Mathf.Max(1, Mathf.RoundToInt(e.Wide / 3));
                        for (int j = 0; j <= posts; j++) { float x = Mathf.Lerp(0.3f, e.Wide - 0.3f, j / (float)posts); e.Box(k, s.Stone, x - 0.24f, x + 0.24f, y + 0.22f, y + 0.92f, 0.08f, 0.4f, false); }
                        int balls = Mathf.RoundToInt(e.Wide / 0.42f); for (int j = 1; j < balls; j++) k.Cyl(s.Stone, e.P(e.Wide * j / balls, y + 0.22f, -0.14f), 0.1f, 0.7f, 5, false, 0.5f, 0.07f);
                    }
                    if (s.Shops == 23) { if (h % 3 != 0 && small > 7) NyTank(k, V(c.x + (h % 2 == 0 ? w : -w) * 0.2f, y + small * 0.05f, c.y + d * 0.14f), 0.9f + h % 4 * 0.1f); k.Block(s.Stone, V(c.x - (h % 2 == 0 ? w : -w) * 0.22f, y, c.y - d * 0.1f), V(2.6f, 2.8f, 3)); break; }
                    EuroChimney(k, l, V(c.x + w * 0.22f, y + small * 0.06f, c.y + 0.5f), 1.7f, north); if (w > 14) EuroChimney(k, l, V(c.x - w * 0.24f, y + small * 0.06f, c.y - 0.5f), 1.7f, north);
                    break;
                }
            }
        }

        static void EuroGable(Kit k, EuroLot l, Material roof, Rect r, float y, float rise, bool ridgeX, float over)
        {
            float half = (ridgeX ? r.height : r.width) / 2, drop = over * rise / half; var c = r.center;
            float a0 = (ridgeX ? r.xMin : r.yMin) - over * 0.6f, a1 = (ridgeX ? r.xMax : r.yMax) + over * 0.6f, m = ridgeX ? c.y : c.x;
            Vector3 A(float along, float across, float h) => ridgeX ? V(along, h, across) : V(across, h, along);
            foreach (int e in new[] { -1, 1 })
            {
                var p0 = A(a0, m + e * (half + over), y - drop); var p1 = A(a0, m, y + rise); var p2 = A(a1, m, y + rise); var p3 = A(a1, m + e * (half + over), y - drop);
                if (Vector3.Cross(p1 - p0, p3 - p0).y > 0) { Lay(k, roof, p0, p1, p2, p3); Lay(k, roof, p3 - Vector3.up * 0.12f, p2 - Vector3.up * 0.12f, p1 - Vector3.up * 0.12f, p0 - Vector3.up * 0.12f); }
                else { Lay(k, roof, p3, p2, p1, p0); Lay(k, roof, p0 - Vector3.up * 0.12f, p1 - Vector3.up * 0.12f, p2 - Vector3.up * 0.12f, p3 - Vector3.up * 0.12f); }
            }
            // Ridge tiles, and the wall under each end.
            var r0 = A(a0, m, y + rise + 0.03f); var r1 = A(a1, m, y + rise + 0.03f); k.Tube(roof, r0, r1, 0.13f, 6, true);
            foreach (int side in ridgeX ? new[] { 2, 3 } : new[] { 0, 1 })
            {
                var e = new Side(r, side); Vector2 U(float x, float g) => new Vector2(l.Id * 128 + 1 + x, 256 + 40 + g) / 2;
                k.Tri(l.L.Wall, e.P(0, y), e.P(e.Wide / 2, y + rise), e.P(e.Wide, y), U(0, 0), U(e.Wide / 2, rise), U(e.Wide, 0));
            }
        }

        static void Aerial(Kit k, Vector3 at, int h)
        {
            var m = Pt("#8E9296", 0.6f); var turn = Quaternion.Euler(0, h % 180, 0);
            k.Tube(m, at, at + V(0, 2.1f, 0), 0.02f, 4, false); k.Tube(m, at + V(0, 2.0f, 0) - turn * V(0.6f, 0, 0), at + V(0, 2.0f, 0) + turn * V(0.6f, 0, 0), 0.012f, 3, false);
            for (int i = 0; i < 6; i++) { var c = at + V(0, 2.0f, 0) + turn * V(-0.55f + i * 0.22f, 0, 0); k.Box(m, c, V(0.012f, 0.012f, 0.62f - i * 0.05f), turn, Vector2.one * 0.5f); }
        }

        /// Two doors in three stand in a stone arch; in Japan none do.
        static bool Arched(EuroLot l) => l.Seed % 3 != 0 && Local != "japan";

        /// The nation whose streets are being dressed.
        static string Local => Abroad.Here == null ? "" : Nations.Id(Abroad.Here.Id);

        /// A little pine in a glazed square pot, clipped into three clouds.
        static void PinePot(Kit k, Vector3 at)
        {
            int turn = Mathf.Abs((int)(at.x * 7 + at.z * 13)); var glaze = Pt(new[] { "#2F4A6E", "#3A3D42", "#5E3A2C" }[turn % 3], 0.6f); k.Cyl(glaze, at, 0.2f, 0.3f, 4, true, 0.5f, 0.27f); var bark = Pt("#4E3A2C"); float a = turn % 360 * Mathf.Deg2Rad; Vector3 o = V(Mathf.Cos(a), 0, Mathf.Sin(a)); Vector3 p0 = at + V(0, 0.28f, 0), p1 = p0 + o * 0.12f + V(0, 0.3f, 0), p2 = p1 - o * 0.2f + V(0, 0.28f, 0); k.Tube(bark, p0, p1, 0.035f, 6, false, 0.028f); k.Tube(bark, p1, p2, 0.028f, 6, false, 0.018f);
            foreach (var (c, r) in new[] { (p1 + o * 0.16f, 0.24f), (p1 - o * 0.14f + V(0, 0.12f, 0), 0.2f), (p2 + V(0, 0.04f, 0), 0.26f) }) { k.Dome(Pt("#2F4B34", 0.1f), c, r, r * 0.55f, 9, 3); k.Dome(Pt("#26402C", 0.1f), c, r, -r * 0.16f, 9, 1); for (int i = 0; i < 26; i++) { float y = 1 - (i + 0.5f) / 26, g = i * 2.39996f, w = Mathf.Sqrt(1 - y * y); var q = c + V(Mathf.Cos(g) * w * r, y * r * 0.55f, Mathf.Sin(g) * w * r); var n = (q - c).normalized * 0.07f; var s = Vector3.Cross(n, Vector3.up).normalized * 0.03f; var m = Pt(i % 2 == 0 ? "#3F6244" : "#4E7450", 0.1f); k.Tri(m, q - s, q + n + V(0, 0.03f, 0), q + s, Vector2.zero, Vector2.up, Vector2.right); k.Tri(m, q + s, q + n + V(0, 0.03f, 0), q - s, Vector2.zero, Vector2.up, Vector2.right); } }
        }

        static void LemonPot(Kit k, Vector3 at, bool lemons)
        {
            lemons &= Local == "italy" || Abroad.Here?.Id == "riviera"; if (Local == "japan") { PinePot(k, at); return; }
            k.Cyl(Pt("#B4623F", 0.15f), at, 0.19f, 0.4f, 9, true, 0.5f, 0.27f); k.Cyl(Pt("#6B4A33"), at + V(0, 0.38f, 0), 0.03f, 0.6f, 5, false);
            var g = Pt(lemons ? "#3F6E34" : "#55713F", 0.12f); var g2 = Pt(lemons ? "#538545" : "#6B8A4C", 0.12f); var g3 = Pt(lemons ? "#2F5528" : "#41592F", 0.1f); var mid = at + V(0, 1.02f, 0);
            k.Dome(g3, mid, 0.36f, 0.36f, 10, 4); k.Dome(g3, mid, 0.36f, -0.34f, 10, 3);
            // Clipped round, leaf by leaf.
            for (int i = 0; i < 150; i++)
            {
                float y = 1 - 2 * (i + 0.5f) / 150, a = i * 2.39996f, w = Mathf.Sqrt(1 - y * y); var o = V(Mathf.Cos(a) * w, y, Mathf.Sin(a) * w); var s = Vector3.Cross(o, i % 2 == 0 ? Vector3.up : V(0.7f, 0.1f, 0.7f)).normalized * 0.045f; var u = Vector3.Cross(s, o).normalized * 0.085f; var c = mid + o * (0.37f + i * 7 % 5 * 0.012f);
                k.Quad(i % 3 == 0 ? g2 : g, c - u, c - s + o * 0.025f, c + u + o * 0.05f, c + s + o * 0.025f, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
            }
            if (lemons) for (int i = 0; i < 5; i++) { float a = i * 1.26f; k.Dome(Pt("#F2D13A", 0.3f), at + V(Mathf.Cos(a) * 0.38f, 1.0f + (i % 3) * 0.12f, Mathf.Sin(a) * 0.38f), 0.05f, 0.08f, 5, 2); }
        }

        /// The street floor from afar: cut stone or plaster, gates, windows, and holes where the shops go.
        static void StreetFloor(EuroBlock b, EuroFace f, EuroLot l, EuroLook s, Side e, int side)
        {
            var k = b.K; float y0 = l.Y, foot = y0 + EuroFoot; int plain = s.Rustic ? 2 : 1;
            void Skin(float x0, float x1, float a, float z, float o = 0) => EuroWall(k, l, e, x0, x1, a, z, plain, x0 + 1, a - y0 + 2, o);
            foreach (var (what, x0, x1, unit) in Street(l, side))
            {
                float mid = (x0 + x1) / 2;
                if (what == 'S' || what == 'N')
                {
                    var shop = ShopOf(unit); e.Box(k, Pt(shop.Color, 0.45f), x0 + 0.02f, x1 - 0.02f, y0 + 3.2f, y0 + 4.02f, 0.06f, 0.25f); e.Box(k, s.Stone, x0, x1, y0 + 4.02f, foot - 0.2f, 0.12f);
                    foreach (float x in new[] { x0, x1 }) e.Box(k, s.Stone, x - 0.16f, x + 0.16f, y0, y0 + 4.02f, 0.1f, 0.2f);
                    e.Wall(b.Shades[side], ShopWall, x0, x1, y0, y0 + 3.2f, -0.12f, unit % 100 * 9);
                    f.Shops.Add((unit, e.P(mid, y0 + 0.03f), e.Turn));
                    var c0 = e.P(x0 + 0.2f, y0 + 0.1f, 0.05f); var c1 = e.P(x1 - 0.2f, y0 + 0.1f, 0.05f); var o = e.Out * 4f;
                    b.Glow.Quad(PoolSoft, c0 + o, c0 - e.Out * 1.2f, c1 - e.Out * 1.2f, c1 + o, Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                }
                else if (what == 'W')
                {
                    float a = mid - s.Cell.x / 2, z = mid + s.Cell.x / 2, lift = 0.35f; EuroBays(l, side, e.Wide, out _, out _, out int c0, out int f0);
                    Skin(x0, a, y0 - l.Deep, foot); Skin(z, x1, y0 - l.Deep, foot); Skin(a, z, y0 - l.Deep, y0 + lift); Skin(a, z, y0 + lift + s.Win.z + 0.32f, foot);
                    // Only the opening and its stone come from the window wall; round it the foot runs on.
                    float m = Mathf.Max(0, s.Win.x - s.Shut.w - 0.02f); Skin(a, a + m, y0 + lift, y0 + lift + s.Win.z + 0.32f); Skin(z - m, z, y0 + lift, y0 + lift + s.Win.z + 0.32f);
                    EuroWall(k, l, e, a + m, z - m, y0 + lift, y0 + lift + s.Win.z + 0.32f, 0, ((c0 + Mathf.RoundToInt(x0 / 3)) % 20) * s.Cell.x + m, f0 * s.Cell.y);
                }
                else if (what == 'G' || what == 'H')
                {
                    // The gate: tall double doors in a stone arch, the light over them.
                    float w = 0.86f, tall = 2.75f; bool round = Arched(l); Skin(x0, mid - w, y0 - l.Deep, foot); Skin(mid + w, x1, y0 - l.Deep, foot); Skin(mid - w, mid + w, y0 + tall + (round ? w : 0.5f), foot);
                    string[] doors = { "#5A3A24", "#2F4A3A", "#3A2A20", "#6B2F28", "#2B3F54" }; var leaf = Pt(what == 'H' ? l.SignBoard == "#F6F2EA" ? "#2E5E7E" : l.SignBoard : doors[l.Seed / 13 % 5], 0.45f);
                    foreach (int q in new[] { -1, 1 })
                    {
                        float h0 = q < 0 ? mid - w : mid, h1 = q < 0 ? mid : mid + w; k.Quad(leaf, e.P(h0, y0, -0.24f), e.P(h0, y0 + tall, -0.24f), e.P(h1, y0 + tall, -0.24f), e.P(h1, y0, -0.24f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                        e.Box(k, s.Stone, q < 0 ? mid - w - 0.26f : mid + w - 0.02f, q < 0 ? mid - w + 0.02f : mid + w + 0.26f, y0, y0 + tall, 0.1f, 0.26f);
                    }
                    if (round)
                    {
                        var glow = Pt("#4A5A60", 0.85f); const int cut = 8;
                        for (int j = 0; j < cut; j++)
                        {
                            float a0 = Mathf.PI * j / cut, a1 = Mathf.PI * (j + 1) / cut; Vector3 A(float a, float r, float o) => e.P(mid - Mathf.Cos(a) * r, y0 + tall + Mathf.Sin(a) * r, o);
                            k.Tri(glow, A(0, 0, -0.2f), A(a0, w, -0.2f), A(a1, w, -0.2f), Vector2.zero, Vector2.up, Vector2.right);
                            k.Quad(s.Stone, A(a0, w - 0.02f, 0.1f), A(a0, w + 0.26f, 0.1f), A(a1, w + 0.26f, 0.1f), A(a1, w - 0.02f, 0.1f), Vector2.zero, Vector2.up / 8, new Vector2(0.15f, 0.12f), new Vector2(0.15f, 0));
                            k.Quad(s.Stone, A(a1, w - 0.02f, -0.24f), A(a0, w - 0.02f, -0.24f), A(a0, w - 0.02f, 0.1f), A(a1, w - 0.02f, 0.1f), Vector2.zero, Vector2.up / 8, new Vector2(0.15f, 0.12f), new Vector2(0.15f, 0));
                            k.Quad(s.Stone, A(a0, w + 0.26f, -0.02f), A(a1, w + 0.26f, -0.02f), A(a1, w + 0.26f, 0.1f), A(a0, w + 0.26f, 0.1f), Vector2.zero, Vector2.up / 8, new Vector2(0.15f, 0.12f), new Vector2(0.15f, 0));
                            // The wall between the arch and the square hole it's set in.
                            float cx = Mathf.Cos((a0 + a1) / 2); Vector3 Rim(float a) => e.P(mid - Mathf.Cos(a) * w, y0 + tall + w, 0);
                            Vector2 U(float a, float y) => new Vector2(l.Id * 128 + 1 + mid - Mathf.Cos(a) * w, plain * 256 + 2 + y) / 2;
                            k.Quad(s.Wall, A(a0, w, 0), Rim(a0), Rim(a1), A(a1, w, 0), U(a0, tall + Mathf.Sin(a0) * w), U(a0, tall + w), U(a1, tall + w), U(a1, tall + Mathf.Sin(a1) * w));
                        }
                    }
                    else { e.Box(k, Pt("#4A5A60", 0.85f), mid - w, mid + w, y0 + tall, y0 + tall + 0.5f, -0.18f, 0.24f); e.Box(k, s.Stone, mid - w - 0.3f, mid + w + 0.3f, y0 + tall + 0.45f, y0 + tall + 0.75f, 0.2f); e.Box(k, s.Stone, mid - w, mid + w, y0 + tall - 0.05f, y0 + tall + 0.05f, 0.02f, 0.24f); }
                    e.Box(k, Sf("slabs", "#A39A8C"), mid - w - 0.3f, mid + w + 0.3f, y0, y0 + 0.13f, 0.34f, 0.25f);
                    var lampAt = e.P(mid + w + 0.55f, y0 + 2.5f, 0.24f); b.Glow.Box(Shapes.Glow(Shapes.Hex("#FFDCA0")), lampAt, V(0.17f, 0.26f, 0.17f), e.Turn, Vector2.one * 0.5f, true, true);
                }
                else Skin(x0, x1, y0 - l.Deep, foot);
            }
            // A plinth of harder stone where the wall meets the street, broken by doors and shops.
            foreach (var (what, x0, x1, _) in Street(l, side)) if (what == 'W' || what == 'P') e.Box(k, Sf("slabs", s.Foot), x0 - 0.02f, x1 + 0.02f, y0 - l.Deep, y0 + 0.42f, 0.07f, 0.02f, false);
        }

        // ---------- Close up ----------

        static readonly string[] ViaNames = { "Via della Luna", "Via dei Mulini", "Vicolo Stretto", "Via Aurelia", "Via dell'Orso", "Via dei Fiori", "Via del Corso Vecchio", "Vicolo del Gallo", "Via San Tomaso", "Via delle Botteghe" };
        static readonly string[] GataNames = { "Storgatan", "Köpmangränd", "Drottningvägen", "Skeppargatan", "Björkgatan", "Kvarngatan", "Smedjegränd", "Prästgatan", "Lindvägen", "Hamngatan" };

        static void FrontParts(EuroBlock b, EuroFace f, EuroLot l)
        {
            var k = f.K; var s = EuroLookOf(l.L.Name); int side = f.Side; var e = EuroSide(l, side); float y0 = l.Y, foot = y0 + EuroFoot; int h = l.Seed + side * 31; bool north = s.Shops == 7;
            var iron = Pt(s.Iron, 0.45f); var earth = Pt("#B4623F", 0.15f);
            EuroBays(l, side, e.Wide, out int n, out float pier, out int c0, out int f0);
            float sill = s.Win.y, head = s.Win.z, m0 = s.Win.x, sw = s.Shut.x, ring = s.Shut.w; int rows = Mathf.Min(l.Floors - 1, 6);
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < n; c++)
                {
                    float x = pier + c * s.Cell.x, a = x + m0, z = x + s.Cell.x - m0, y = foot + r * s.Cell.y, mid = (a + z) / 2; int dice = Mathf.Abs(h * 13 + r * 7 + c * 5 + r * c * 3) % 100;
                    float cx = c0 + c, cy = f0 + r; bool shut = sw > 0.01f && (cx * 7 + cy * 13 + l.Id * 5) % 17 < s.Shut.y;
                    bool balcony = r > 0 || s.Noble ? dice < s.Balconies * 100 || (s.Noble && r == 0 && c == n / 2) : dice < s.Balconies * 50;
                    e.Box(k, s.Stone, a - ring - 0.06f, z + ring + 0.06f, y + sill - 0.14f, y + sill, 0.13f, 0.01f);
                    if (s.Shut.z < 0.5f && r < 5) e.Box(k, s.Stone, a - ring - 0.04f, z + ring + 0.04f, y + head + ring, y + head + ring + 0.1f, 0.15f, 0.01f);
                    if (s.Noble && r == 0) Pediment(k, s.Stone, e, a - ring - 0.1f, z + ring + 0.1f, y + head + ring + 0.1f, c % 2 == 0);
                    if (sw > 0.01f && r < 5)
                    {
                        // Real slats would be thousands of faces: the slab shows the piece of painted wall behind it.
                        float top = s.Shut.z > 0.5f ? head - (z - a) * 0.45f : head;
                        void Leaf(float p, float q)
                        {
                            EuroWall(k, l, e, p, q, y + sill, y + top, 0, cx * s.Cell.x + (p - x), cy * s.Cell.y + sill, 0.055f);
                            var m = s.Shutter(l.Id); Vector3 A(float xx, float yy, float o) => e.P(xx, y + yy, o);
                            k.Quad(m, A(p, sill, 0), A(p, top, 0), A(p, top, 0.055f), A(p, sill, 0.055f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right); k.Quad(m, A(q, sill, 0.055f), A(q, top, 0.055f), A(q, top, 0), A(q, sill, 0), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                            k.Quad(m, A(p, top, 0.055f), A(p, top, 0), A(q, top, 0), A(q, top, 0.055f), Vector2.zero, Vector2.up, Vector2.one, Vector2.right);
                        }
                        if (shut) { Leaf(a, mid - 0.008f); Leaf(mid + 0.008f, z); }
                        else { Leaf(a - ring - sw, a - ring); Leaf(z + ring, z + ring + sw); }
                    }
                    if (balcony && HabitGallery(k, l, e, a, z, y, r, dice)) continue; if (balcony) { Balcony(k, s, iron, e, a - ring - 0.35f, z + ring + 0.35f, y + 0.1f, dice); continue; }
                    if (HabitWindow(k, l, e, iron, a, z, y, sill, head, r, dice)) continue;
                    dice = (dice * 37 + 11) % 100;
                    if (dice < s.Flowers * 100) FlowerBox(k, e, a, z, y + sill, dice, north ? "#4A3A2C" : "#B4623F");
                    else if (dice < s.Flowers * 100 + s.Wash * 100 && r > 0) Washing(k, e, a - 0.35f, z + 0.35f, y + sill - 0.3f, dice);
                    else if (dice > 95 && !north) { k.Box(Pt("#D2D3CE", 0.35f), e.P(mid, y + sill - 0.5f, 0.2f), V(0.8f, 0.55f, 0.32f), e.Turn, Vector2.one * 0.5f, true, true); k.Cyl(Pt("#5E6468", 0.4f), e.P(mid - 0.12f, y + sill - 0.5f, 0.362f), 0.01f, 0.01f, 4); k.Ring(Pt("#70767A", 0.4f), e.P(mid - 0.14f, y + sill - 0.66f, 0.2f), 0.21f, 0.3f, 10); }
                    // Iron anchors holding the old beams, between the floors.
                    if (s.Tops[0] == EuroTop.GableOut && c < n && r % 2 == 0 && c % 2 == 0) { float ax = x, ay = y - 0.05f; k.Tube(iron, e.P(ax - 0.14f, ay - 0.28f, 0.04f), e.P(ax + 0.14f, ay + 0.28f, 0.04f), 0.025f, 4); k.Tube(iron, e.P(ax + 0.14f, ay - 0.28f, 0.04f), e.P(ax - 0.14f, ay + 0.28f, 0.04f), 0.025f, 4); }
                }
            if (s.Shops == 23 && n >= 3 && l.Floors > 3 && (l.L.Name == "ny brick" || l.L.Name == "ny iron" && h % 2 == 0)) NyEscape(k, e, s, foot, rows, n, pier);
            HabitFront(k, f, l, e, iron, h);
            // Brackets under the cornice.
            float yTop = y0 + l.Tall; if (l.Top != EuroTop.GableOut && Local != "japan") { int many = Mathf.RoundToInt(e.Wide / (north ? 0.6f : 0.75f)); for (int i = 0; i <= many; i++) { float x = Mathf.Lerp(0.12f, e.Wide - 0.12f, i / (float)many); e.Box(k, s.Stone, x - 0.07f, x + 0.07f, yTop - 0.32f, yTop - 0.1f, 0.34f, 0); } }
            // Rain pipes at the ends, green or copper, with their collars.
            foreach (float x in e.Wide > 14 ? new[] { 0.16f, e.Wide - 0.16f } : new[] { 0.16f })
            {
                if (l.Floors < 2) continue; var pipe = Pt(north ? "#7FA596" : "#8A7A5E", 0.45f); k.Tube(pipe, e.P(x, y0 + (north ? 0.25f : 2.1f), 0.12f), e.P(x, yTop - 0.35f, 0.12f), 0.055f, 6, false); if (!north) k.Tube(Pt("#3A3D40", 0.5f), e.P(x, y0 + 0.05f, 0.12f), e.P(x, y0 + 2.1f, 0.12f), 0.065f, 6, false);
                for (float y = y0 + 2; y < yTop; y += 2.6f) k.Box(iron, e.P(x, y, 0.09f), V(0.16f, 0.05f, 0.16f), e.Turn, Vector2.one * 0.5f, true, true); k.Tube(pipe, e.P(x, y0 + 0.28f, 0.12f), e.P(x, y0 + 0.1f, 0.3f), 0.055f, 6, false);
            }
            foreach (var (what, x0, x1, unit) in Street(l, side))
            {
                float mid = (x0 + x1) / 2;
                if (what == 'G' || what == 'H') Gate(k, f, l, s, e, mid, y0, what == 'H', h, north);
                else if (what == 'W')
                {
                    // Bars over the street-floor windows, bowed out at the foot.
                    float a = mid - s.Cell.x / 2 + s.Win.x, z = mid + s.Cell.x / 2 - s.Win.x, lo = y0 + 0.35f + sill, hi = y0 + 0.35f + head; e.Box(k, s.Stone, a - ring - 0.08f, z + ring + 0.08f, lo - 0.16f, lo, 0.17f, 0.01f);
                    if (!north && h % 4 != 0) { for (float x = a + 0.05f; x < z; x += 0.16f) k.Tube(iron, e.P(x, lo, 0.1f), e.P(x, hi - 0.05f, 0.1f), 0.012f, 4, false); foreach (float t in new[] { 0.12f, 0.5f, 0.88f }) k.Box(iron, e.P(mid, Mathf.Lerp(lo, hi, t), 0.1f), V(z - a + 0.1f, 0.03f, 0.02f), e.Turn, Vector2.one * 0.5f, true, true); }
                    else if ((h + (int)x0) % 3 == 0) FlowerBox(k, e, a, z, lo, h + (int)x0, north ? "#4A3A2C" : "#B4623F");
                }
                else
                {
                    if (what != 'S' && what != 'N') continue;
                    var shop = ShopOf(unit); float door = UnitDoor(unit);
                    if (shop.Kind == "diner" || shop.Kind == "bakery")
                    {
                        // Two tables on the sidewalk, clear of the door.
                        foreach (float t in new[] { -3.4f, -1.4f, 1.4f, 3.4f })
                        {
                            if (Mathf.Abs(t - door) < 1.7f) continue; var at = e.P(mid + t, y0 + 0.05f, 0.95f); float yaw = Mathf.Atan2(e.Out.x, e.Out.z) * Mathf.Rad2Deg; var p = new Pen(k, at.x, at.z, yaw, at.y);
                            RoundTable(p, north ? "#C9B08A" : "#8A5A3A", 0.33f); foreach (int q in new[] { -1, 1 }) { var cAt = at + e.Right * (q * 0.62f); Chair(new Pen(k, cAt.x, cAt.z, yaw + (q > 0 ? 90 : -90) * -1, at.y), north ? "#D9C6A0" : "#6E4A2E", iron); }
                            Cup(p, 0.1f, 0.76f, 0.08f); k.Cyl(Pt("#F2EDE2"), p.P(-0.1f, 0.755f, -0.05f), 0.08f, 0.012f, 10);
                        }
                    }
                    else if (shop.Kind == "flowers" || h % 2 == 0) foreach (int q in new[] { -1, 1 }) LemonPot(k, e.P(mid + door + q * 1.55f, y0 + 0.05f, 0.42f), !north && shop.Kind != "flowers");
                }
            }
            // The street's name on the corner, and what leans on walls.
            if (h % 3 == 0 || l.Streets != (1 << side))
            {
                var at = e.P(e.Wide > 4 ? 0.9f : e.Wide / 2, foot - 0.62f, 0.05f); e.Box(k, north ? Pt("#1E3F6E", 0.5f) : Sf("marble", "#EDE8DC"), 0.25f, 1.65f, foot - 0.86f, foot - 0.38f, 0.045f);
                var t = new GameObject("Street name").transform; t.SetParent(f.Near.transform, false); t.localPosition = e.P(0.95f, foot - 0.62f, 0.052f); t.localRotation = e.Turn;
                var own = EuroCity.StreetsOf(Abroad.Here?.Id); int pick = Mathf.Abs(b.Lots[0].Seed + side * 3); Letters(t, Vector3.zero, own != null ? own[pick % own.Length].ToUpperInvariant() : north ? GataNames[pick % 10] : ViaNames[pick % 10].ToUpperInvariant(), Shapes.Hex(north ? "#F4F1EA" : "#2E2A26"), 1.3f, 0.3f);
            }
        }

        static void Pediment(Kit k, Material m, Side e, float a, float z, float y, bool pointed)
        {
            float mid = (a + z) / 2, half = (z - a) / 2, rise = half * 0.42f; const float o = 0.2f;
            if (pointed) { k.Tri(m, e.P(a, y, o - 0.06f), e.P(mid, y + rise, o - 0.06f), e.P(z, y, o - 0.06f), Vector2.zero, Vector2.up / 4, Vector2.right / 2); foreach (int q in new[] { -1, 1 }) { Vector3 p = e.P(mid + q * half, y + 0.03f, o / 2), t = e.P(mid, y + rise + 0.03f, o / 2); var d = t - p; k.Box(m, (p + t) / 2, V(o, 0.1f, d.magnitude + 0.04f), Quaternion.LookRotation(d), Vector2.one * 0.5f, true, true); } return; }
            const int cut = 5; for (int i = 0; i < cut; i++)
            {
                float t0 = i / (float)cut, t1 = (i + 1) / (float)cut; float Y(float t) => y + rise * 0.8f * Mathf.Sin(Mathf.PI * (0.12f + 0.76f * t)); Vector3 p = e.P(Mathf.Lerp(a, z, t0), Y(t0), o / 2), q = e.P(Mathf.Lerp(a, z, t1), Y(t1), o / 2); var d = q - p;
                k.Box(m, (p + q) / 2, V(o, 0.1f, d.magnitude + 0.03f), Quaternion.LookRotation(d), Vector2.one * 0.5f, true, true); k.Quad(m, e.P(Mathf.Lerp(a, z, t0), y, o - 0.08f), e.P(Mathf.Lerp(a, z, t0), Y(t0), o - 0.08f), e.P(Mathf.Lerp(a, z, t1), Y(t1), o - 0.08f), e.P(Mathf.Lerp(a, z, t1), y, o - 0.08f), Vector2.zero, Vector2.up / 4, Vector2.one / 4, Vector2.right / 4);
            }
        }

        static void Balcony(Kit k, EuroLook s, Material iron, Side e, float a, float z, float y, int dice)
        {
            const float deep = 0.95f, rail = 1.0f; float mid = (a + z) / 2;
            if (Local == "japan")
            {
                // A plain slab with a closed front, a pole for the washing, an air conditioner on the floor and now and then the bedding out to air.
                var front = Pt(new[] { "#D9D6CC", "#B9C4C6", "#C9BBA6" }[dice % 3], 0.3f); k.Box(s.Stone, e.P(mid, y - 0.09f, deep / 2), V(z - a, 0.18f, deep), e.Turn, Vector2.one * 0.5f, true, true); k.Box(front, e.P(mid, y + 0.52f, deep - 0.03f), V(z - a, 1.04f, 0.06f), e.Turn, Vector2.one * 0.5f, true, true); foreach (float x in new[] { a + 0.03f, z - 0.03f }) k.Box(front, e.P(x, y + 0.52f, deep / 2), V(0.06f, 1.04f, deep - 0.06f), e.Turn, Vector2.one * 0.5f); k.Box(iron, e.P(mid, y + 1.1f, deep - 0.03f), V(z - a, 0.05f, 0.07f), e.Turn, Vector2.one * 0.5f, true, true);
                k.Tube(iron, e.P(a + 0.1f, y + 1.95f, 0.55f), e.P(z - 0.1f, y + 1.95f, 0.55f), 0.015f, 4, false); if (dice % 3 == 0) k.Box(Pt("#E6E6E0", 0.3f), e.P(z - 0.55f, y + 0.3f, 0.35f), V(0.8f, 0.6f, 0.32f), e.Turn, Vector2.one * 0.5f); if (dice % 4 == 1) { var m = Sf("weave", dice % 8 == 1 ? "#F1EDE4" : "#A9C0D6"); k.Box(m, e.P(mid - 0.3f, y + 0.75f, deep + 0.05f), V(1.1f, 0.9f, 0.08f), e.Turn, Vector2.one * 0.5f, true, true); }
                if (dice % 5 < 2) for (int i = 0; i < 4; i++) k.Box(Sf("weave", new[] { "#F1EDE4", "#C94A3C", "#4A78A8", "#E3C25A", "#6E9A74" }[(dice + i) % 5]), e.P(a + 0.5f + i * 0.5f, y + 1.6f, 0.55f), V(0.4f, 0.66f, 0.02f), e.Turn, Vector2.one * 0.5f); return;
            }
            k.Box(s.Stone, e.P(mid, y - 0.07f, deep / 2), V(z - a, 0.14f, deep), e.Turn, Vector2.one * 0.5f, true, true); k.Box(s.Stone, e.P(mid, y - 0.17f, deep / 2 - 0.05f), V(z - a - 0.14f, 0.08f, deep - 0.1f), e.Turn, Vector2.one * 0.5f, false, true);
            foreach (float x in new[] { a + 0.25f, z - 0.25f }) { k.Box(s.Stone, e.P(x, y - 0.32f, 0.27f), V(0.16f, 0.24f, 0.54f), e.Turn, Vector2.one * 0.5f, false, true); k.Box(s.Stone, e.P(x, y - 0.5f, 0.13f), V(0.14f, 0.2f, 0.26f), e.Turn, Vector2.one * 0.5f, false, true); }
            void Bar(float x, float o) => k.Tube(iron, e.P(x, y, o), e.P(x, y + rail, o), 0.011f, 3, false);
            for (float x = a + 0.05f; x < z; x += 0.13f) Bar(x, deep - 0.05f); foreach (float x in new[] { a + 0.05f, z - 0.05f }) for (float o = 0.1f; o < deep - 0.1f; o += 0.14f) Bar(x, o);
            foreach (float t in new[] { 0.06f, rail }) { k.Box(iron, e.P(mid, y + t, deep - 0.05f), V(z - a - 0.06f, 0.035f, 0.04f), e.Turn, Vector2.one * 0.5f, true, true); foreach (float x in new[] { a + 0.05f, z - 0.05f }) k.Box(iron, e.P(x, y + t, deep / 2), V(0.04f, 0.035f, deep - 0.06f), e.Turn, Vector2.one * 0.5f, true, true); }
            if (dice % 3 != 0) { int many = Mathf.RoundToInt((z - a) / 0.34f); for (int i = 0; i < many; i++) Blooms(k, e.P(a + 0.2f + i * (z - a - 0.4f) / Mathf.Max(1, many - 1), y + 0.72f, deep + 0.03f), dice + i); k.Box(Pt("#B4623F", 0.15f), e.P(mid, y + 0.66f, deep + 0.03f), V(z - a - 0.2f, 0.16f, 0.18f), e.Turn, Vector2.one * 0.5f, true, true); }
            if (dice % 2 == 0) LemonPot(k, e.P(a + 0.35f, y, 0.4f), s.Shops == 6);
        }

        static readonly string[] EuroPetals = { "#D9364F", "#E8607A", "#F2C14E", "#F1ECE4", "#B05CC0", "#E2543C" };
        public static void Blooms(Kit k, Vector3 at, int i)
        {
            k.Dome(Pt("#477534", 0.1f), at, 0.17f, 0.17f, 6, 2); var p = Pt(EuroPetals[Mathf.Abs(i / 2 + i % 3) % 6], 0.15f);
            for (int j = 0; j < 3; j++) { float a = (i + j) * 2.1f; k.Dome(p, at + V(Mathf.Cos(a) * 0.1f, 0.09f + j * 0.025f, Mathf.Sin(a) * 0.1f), 0.05f, 0.055f, 5, 1); }
            k.Tri(Pt("#588A40", 0.1f), at + V(-0.07f, 0.02f, 0), at + V(0.07f, 0.02f, 0), at + V(0.02f, -0.3f, 0.02f), Vector2.zero, Vector2.up, Vector2.right); k.Tri(Pt("#588A40", 0.1f), at + V(0.07f, 0.02f, 0), at + V(-0.07f, 0.02f, 0), at + V(0.02f, -0.3f, 0.02f), Vector2.zero, Vector2.up, Vector2.right);
        }

        static void FlowerBox(Kit k, Side e, float a, float z, float y, int dice, string hex)
        {
            k.Box(Pt(hex, 0.2f), e.P((a + z) / 2, y + 0.1f, 0.2f), V(z - a, 0.2f, 0.2f), e.Turn, Vector2.one * 0.5f, true, true); int n = Mathf.Max(2, Mathf.RoundToInt((z - a) / 0.26f));
            for (int i = 0; i < n; i++) Blooms(k, e.P(a + (i + 0.5f) * (z - a) / n, y + 0.18f, 0.22f), dice + i * (dice % 2));
        }

        static void Washing(Kit k, Side e, float a, float z, float y, int dice)
        {
            var arm = Pt("#8E9296", 0.6f); foreach (float x in new[] { a, z }) k.Tube(arm, e.P(x, y, 0), e.P(x, y, 0.55f), 0.014f, 4, false); foreach (float o in new[] { 0.3f, 0.5f }) k.Tube(arm, e.P(a, y, o), e.P(z, y, o), 0.006f, 3, false);
            string[] cloth = { "#F1EDE4", "#C94A3C", "#4A78A8", "#E3C25A", "#F1EDE4", "#6E9A74", "#D98AA0" }; float at = a + 0.08f; int i = 0;
            while (at < z - 0.25f) { float w = 0.24f + (dice + i * 5) % 4 * 0.09f, d = 0.35f + (dice + i * 3) % 5 * 0.1f; w = Mathf.Min(w, z - at - 0.03f); var m = Sf("weave", cloth[(dice + i * 2) % 7]); float o = i % 2 == 0 ? 0.5f : 0.3f; k.Box(m, e.P(at + w / 2, y - d / 2, o), V(w, d, 0.012f), e.Turn * Quaternion.Euler(i % 3 * 3 - 3, 0, 0), Vector2.one * 0.5f, false); at += w + 0.05f; i++; }
        }

        /// Panels, ring handles, bells, a lantern on its arm, two pots.
        static void Gate(Kit k, EuroFace f, EuroLot l, EuroLook s, Side e, float mid, float y0, bool own, int h, bool north)
        {
            const float w = 0.86f, tall = 2.75f, o = -0.24f; var brass = Surf.Get("brushed", "#B8925A") ?? Pt("#B8925A", 0.7f); var iron = Pt("#1F2123", 0.45f);
            string[] doors = { "#5A3A24", "#2F4A3A", "#3A2A20", "#6B2F28", "#2B3F54" }; string hex = own ? l.SignBoard == "#F6F2EA" ? "#2E5E7E" : l.SignBoard : doors[l.Seed / 13 % 5]; var leaf = Pt(hex, 0.45f); var deep = Pt(hex, 0.2f);
            void B(Material m, float x0, float x1, float a, float z, float to) => k.Box(m, e.P((x0 + x1) / 2, y0 + (a + z) / 2, o + to / 2), V(x1 - x0, z - a, to), e.Turn, Vector2.one * 0.5f, true, true);
            foreach (int q in new[] { -1, 1 })
            {
                float c = mid + q * w / 2; foreach (var (a, z) in new[] { (0.22f, 0.8f), (0.95f, 1.85f), (2.0f, 2.55f) }) { B(leaf, c - 0.33f, c + 0.33f, a, z, 0.03f); B(deep, c - 0.25f, c + 0.25f, a + 0.08f, z - 0.08f, 0.045f); }
                k.Dome(brass, e.P(mid + q * 0.13f, y0 + 1.12f, o + 0.03f), 0.045f, 0.05f, 7, 2); k.Tube(brass, e.P(mid + q * 0.13f - 0.05f, y0 + 1.42f, o + 0.05f), e.P(mid + q * 0.13f + 0.05f, y0 + 1.42f, o + 0.05f), 0.055f, 9);
            }
            B(leaf, mid - 0.035f, mid + 0.035f, 0.05f, tall, 0.05f); if (Arched(l)) for (int j = 1; j < 5; j++) { float a = Mathf.PI * j / 5; k.Tube(iron, e.P(mid, y0 + tall, -0.19f), e.P(mid - Mathf.Cos(a) * w, y0 + tall + Mathf.Sin(a) * w, -0.19f), 0.014f, 4, false); }
            // Bells, the lantern, the number.
            e.Box(k, brass, mid - w - 0.62f, mid - w - 0.42f, y0 + 1.15f, y0 + 1.6f, 0.02f); for (int j = 0; j < 4; j++) k.Dome(iron, e.P(mid - w - 0.56f, y0 + 1.24f + j * 0.09f, 0.02f), 0.012f, 0.012f, 5, 1);
            var lamp = e.P(mid + w + 0.55f, y0 + 2.5f, 0.24f); k.Tube(iron, e.P(mid + w + 0.55f, y0 + 2.85f, 0), lamp + V(0, 0.32f, 0), 0.02f, 5, false); k.Cyl(iron, lamp + V(0, 0.15f, 0), 0.15f, 0.13f, 6, true, 0.5f, 0.03f); k.Box(Pt("#EADDBE", 0.7f), lamp, V(0.15f, 0.25f, 0.15f), e.Turn, Vector2.one * 0.5f, false); k.Cyl(iron, lamp - V(0, 0.17f, 0), 0.08f, 0.04f, 6, true, 0.5f, 0.11f);
            foreach (int a in new[] { -1, 1 }) foreach (int c in new[] { -1, 1 }) k.Box(iron, lamp + e.Turn * V(a * 0.085f, 0, c * 0.085f), V(0.016f, 0.28f, 0.016f), e.Turn, Vector2.one * 0.5f, false);
            e.Box(k, Pt(north ? "#1E3F6E" : "#F2EDE0", 0.5f), mid + w + 0.36f, mid + w + 0.62f, y0 + 1.75f, y0 + 2.01f, 0.02f);
            if (h % 2 == 0 || own) foreach (int q in new[] { -1, 1 }) LemonPot(k, e.P(mid + q * (w + 0.62f), y0 + 0.05f, 0.4f), !north);
            if (!own || l.Sign == null) return;
            e.Box(k, Pt(l.SignBoard, 0.4f), mid - 1.5f, mid + 1.5f, y0 + 3.68f, y0 + 4.18f, 0.12f); e.Box(k, brass, mid - 1.54f, mid + 1.54f, y0 + 3.64f, y0 + 4.22f, 0.09f);
            var t = new GameObject("House name").transform; t.SetParent(f.Near.transform, false); t.localPosition = e.P(mid, y0 + 3.93f, 0.13f); t.localRotation = e.Turn; Letters(t, Vector3.zero, l.Sign, Shapes.Hex(l.SignInk), 2.8f, 0.4f);
        }
    }
}
