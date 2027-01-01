using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// The streets of the countries you fly to, at Main Street's level of detail. While a country is
    /// being built it only files what stands where: footprints, floors, looks. The buildings
    /// themselves are put up a few milliseconds at a time as you come near and taken down behind
    /// you, so a whole country costs the memory of the few blocks round you.
    /// Bodies (walls, roofs, cornices) are here; shops, shutters, balconies are in TownEuroFront.cs.
    public partial class Town
    {
        enum EuroTop { Tiles, Terrace, Mansard, GableOut, Gable, Low }

        class EuroLook
        {
            public string Name, Set = "stucco", Trim, Frame, Glass = "#C6D2D2", Foot, RoofSet = "rooftile", RoofHex = "#B4643F", Iron = "#23262A";
            public string[] Walls, Shutters = { "#3F5A45", "#5B4632", "#4E6470", "#2F4A3A" };
            public float Zoom = 1, Floor = 3.5f;
            public Vector4 Cell, Win, Bars, Life = new Vector4(0.5f, 0.6f, 0.06f, 0), Shut;
            public bool Rustic, Noble, Quiet;           // cut stone at the foot; pediments over the best windows
            public float Balconies = 0.1f, Flowers = 0.12f, Wash;
            public EuroTop[] Tops = { EuroTop.Tiles };
            public int Shops = 6;                // which table of shops
            public Material Wall, Stone, Roof;
            Material[] paint, shutter;
            public Material Paint(int id) { paint ??= new Material[8]; id %= 8; return paint[id] != null ? paint[id] : paint[id] = Surf.Get(Set, Walls[id % Walls.Length], Zoom); }
            public Material Shutter(int id) { shutter ??= new Material[4]; id = id / 8 % 4; return shutter[id] != null ? shutter[id] : shutter[id] = Pt(Shutters[id % Shutters.Length], 0.3f); }
        }

        static readonly Dictionary<string, EuroLook> euroLooks = new Dictionary<string, EuroLook>
        {
            // Aurelia: warm plaster, louvered shutters, tiled roofs and terraces.
            ["roman"] = new EuroLook { Walls = new[] { "#D9A066", "#E3B57E", "#C9714A", "#E8C99A", "#D88C5A", "#E9D6B0", "#B9583C", "#D8B083" }, Trim = "#E6DCC8", Frame = "#EDE6D6", Foot = "#CDBFA5",
                Cell = new Vector4(3, 3.5f, 1, 4.5f), Win = new Vector4(0.95f, 0.75f, 2.65f, 0.22f), Bars = new Vector4(2, 3, 0.05f, 0), Shut = new Vector4(0.52f, 4, 0, 0.14f), Tops = new[] { EuroTop.Tiles, EuroTop.Tiles, EuroTop.Terrace, EuroTop.Gable }, Wash = 0.05f },
            ["noble"] = new EuroLook { Walls = new[] { "#E2D3B4", "#D9BC8E", "#CFA377", "#E9DEC6", "#C98F6A", "#D8C7A2", "#DDB88A", "#C7B08A" }, Trim = "#EFE7D6", Frame = "#3A3128", Foot = "#C9BB9E", Rustic = true, Noble = true, Floor = 4,
                Cell = new Vector4(3, 4, 1, 5.5f), Win = new Vector4(0.86f, 0.7f, 2.95f, 0.3f), Bars = new Vector4(2, 3, 0.055f, 0.16f), Shut = new Vector4(0, 0, 0, 0.2f), Tops = new[] { EuroTop.Tiles, EuroTop.Terrace, EuroTop.Low }, Balconies = 0.14f, Flowers = 0.03f },
            // Positina: sherbet colors, arched windows, white terraces.
            ["riviera"] = new EuroLook { Quiet = true, Walls = new[] { "#F2C9A8", "#F4E3B8", "#EFA58C", "#F6F0E2", "#F3D27E", "#E9B7B0", "#DDE3D2", "#F0B878" }, Trim = "#FAF6EC", Frame = "#F7F2E6", Foot = "#EFE6D4", Shutters = new[] { "#3E7F86", "#4C6B45", "#7A4A32", "#2F5F8A" }, RoofHex = "#C0704A",
                Cell = new Vector4(3, 3.4f, 1, 4), Win = new Vector4(0.95f, 0.5f, 2.55f, 0.24f), Bars = new Vector4(2, 2, 0.05f, 0), Shut = new Vector4(0.52f, 3, 1, 0.13f), Tops = new[] { EuroTop.Terrace, EuroTop.Terrace, EuroTop.Tiles }, Balconies = 0.34f, Flowers = 0.3f, Wash = 0.04f },
            // Laguna Serena: brick reds and pinks, pointed windows in white stone.
            ["laguna"] = new EuroLook { Quiet = true, Walls = new[] { "#B9583F", "#D98E6A", "#E3B98C", "#C9705A", "#E8CFA8", "#A84A38", "#D9A58A", "#E2B06E" }, Trim = "#F1ECE2", Frame = "#EFE9DC", Foot = "#E4DCCB", Shutters = new[] { "#3E5E3A", "#5C4632", "#2F4A3A", "#6A4A3A" }, Rustic = true,
                Cell = new Vector4(3, 3.5f, 1, 5), Win = new Vector4(0.95f, 0.5f, 2.95f, 0.26f), Bars = new Vector4(2, 3, 0.05f, 0.1f), Shut = new Vector4(0.42f, 3, 2, 0.17f), Tops = new[] { EuroTop.Tiles, EuroTop.Tiles, EuroTop.Terrace }, Balconies = 0.2f, Flowers = 0.16f, Wash = 0.06f },
            // Hill towns and farms: rough stone, brown shutters.
            ["tuscan"] = new EuroLook { Quiet = true, Set = "ashlar", Zoom = 1.5f, Walls = new[] { "#C9AE82", "#BFA27A", "#D3BD94", "#B5986E", "#CBB48E", "#C2A580", "#D8C5A0", "#B9A07C" }, Trim = "#DCCBA8", Frame = "#E3D8C2", Foot = "#B49C76", Shutters = new[] { "#6B4A30", "#5A6B45", "#7A5A3C", "#4C5A48" }, RoofHex = "#B06A45",
                Cell = new Vector4(3.1f, 3.3f, 1, 4.5f), Win = new Vector4(1.02f, 0.85f, 2.45f, 0.3f), Bars = new Vector4(2, 2, 0.055f, 0), Shut = new Vector4(0.48f, 4, 0, 0.13f), Tops = new[] { EuroTop.Tiles, EuroTop.Gable }, Balconies = 0.05f, Flowers = 0.2f },
            // Florence: ochre and cream plaster, stone round the windows, deep eaves.
            ["florentine"] = new EuroLook { Walls = new[] { "#E4C68C", "#D9B06A", "#EAD9B0", "#C99A5E", "#E6CFA0", "#D2A874", "#EFE2C2", "#C68E5A" }, Trim = "#BFB199", Frame = "#EDE6D6", Foot = "#A99C84", Shutters = new[] { "#4A5E45", "#5E4A36", "#3F5648", "#6B5A44" },
                Cell = new Vector4(3, 3.6f, 1, 4.6f), Win = new Vector4(0.95f, 0.8f, 2.75f, 0.26f), Bars = new Vector4(2, 3, 0.05f, 0), Shut = new Vector4(0.5f, 4, 0, 0.16f), Tops = new[] { EuroTop.Tiles, EuroTop.Tiles, EuroTop.Low }, Balconies = 0.04f, Flowers = 0.08f },
            ["tuscan palace"] = new EuroLook { Set = "ashlar", Zoom = 1.3f, Walls = new[] { "#C4A878", "#CDB48A", "#B99C6E", "#D6C49E", "#C9AE82", "#BFA27A", "#D3BD94", "#C2A98C" }, Trim = "#D8C7A2", Frame = "#3A3128", Foot = "#A8916A", Rustic = true, Floor = 4.6f,
                Cell = new Vector4(3.6f, 4.6f, 1, 6), Win = new Vector4(0.8f, 0.9f, 3.4f, 0.34f), Bars = new Vector4(2, 3, 0.055f, 0.12f), Shut = new Vector4(0, 0, 0, 0.2f), Tops = new[] { EuroTop.Tiles, EuroTop.Low }, Balconies = 0, Flowers = 0 },
            // Milan: tall grey, sand and yellow apartment houses, iron balconies, stone below.
            ["milanese"] = new EuroLook { Walls = new[] { "#E3C67A", "#D9CDB4", "#C9B79A", "#E8DCC0", "#B8AFA2", "#D8B26A", "#CFC3AE", "#C49A6C" }, Trim = "#E2DACA", Frame = "#EFE9DC", Foot = "#A39A8C", Rustic = true, Floor = 3.8f, Shutters = new[] { "#5A6258", "#4C5552", "#6A5E4E", "#3F4A48" },
                Cell = new Vector4(3, 3.8f, 1, 5.2f), Win = new Vector4(0.9f, 0.6f, 2.95f, 0.26f), Bars = new Vector4(2, 3, 0.05f, 0.08f), Shut = new Vector4(0.46f, 4, 0, 0.14f), Tops = new[] { EuroTop.Tiles, EuroTop.Mansard, EuroTop.Low }, Balconies = 0.3f, Flowers = 0.12f },
            // Modena: ochre, brick red and plaster yellow, green shutters, tiles.
            ["modenese"] = new EuroLook { Walls = new[] { "#D9A44E", "#C4683F", "#E3BC6A", "#B8553A", "#E8CF96", "#CC8452", "#D8B77C", "#A94B36" }, Trim = "#E6DAC2", Frame = "#F0E8D6", Foot = "#9A8E7E", Rustic = true, Floor = 3.7f, Shutters = new[] { "#3E5E48", "#4A6B52", "#5E4A36", "#34504A" },
                Cell = new Vector4(3, 3.7f, 1, 4.9f), Win = new Vector4(0.9f, 0.55f, 2.8f, 0.25f), Bars = new Vector4(2, 3, 0.05f, 0.08f), Shut = new Vector4(0.48f, 4, 0, 0.15f), Tops = new[] { EuroTop.Tiles, EuroTop.Tiles, EuroTop.Low }, Balconies = 0.22f, Flowers = 0.2f },
            // Naples: sun-worn reds, yellows and pinks, a balcony at every window, washing across.
            ["neapolitan"] = new EuroLook { Walls = new[] { "#D98A5A", "#E6B55C", "#C9604A", "#E8C99A", "#D9A28C", "#B9543F", "#EBD79E", "#CF8E72" }, Trim = "#D6CCBA", Frame = "#EDE6D6", Foot = "#7E776E", Shutters = new[] { "#3E6650", "#5E4A36", "#3F5F7A", "#4A6B45" },
                Cell = new Vector4(3, 3.6f, 1, 4.6f), Win = new Vector4(0.95f, 0.25f, 2.75f, 0.24f), Bars = new Vector4(2, 3, 0.05f, 0), Shut = new Vector4(0.5f, 4, 0, 0.16f), Tops = new[] { EuroTop.Terrace, EuroTop.Terrace, EuroTop.Tiles }, Balconies = 0.55f, Flowers = 0.24f, Wash = 0.22f },
            // Paris: cream limestone, tall windows down to the floor, iron balconies, zinc roofs with rooms in them.
            ["parisian"] = new EuroLook { Walls = new[] { "#E6DCC6", "#DDD1B8", "#EAE2D0", "#D8CBB0", "#E3D6BC", "#D3C6AE", "#EDE5D4", "#DCCFB4" }, Trim = "#EFE8D8", Frame = "#F2EFE6", Foot = "#CFC4AC", Rustic = true, Floor = 3.4f, RoofSet = "copper", RoofHex = "#87929A", Shops = 9, Shutters = new[] { "#D9D6CC", "#C9CCC8", "#B9C0C0", "#E3DFD3" }, Iron = "#1E2124",
                Cell = new Vector4(2.5f, 3.4f, 1, 4.8f), Win = new Vector4(0.58f, 0.3f, 2.75f, 0.2f), Bars = new Vector4(2, 3, 0.05f, 0.06f), Shut = new Vector4(0.36f, 5, 0, 0.12f), Tops = new[] { EuroTop.Mansard }, Balconies = 0.6f, Flowers = 0.14f },
            ["haussmann"] = new EuroLook { Set = "ashlar", Zoom = 1.6f, Walls = new[] { "#E3D8BF", "#DACDB2", "#E8DFCA", "#D5C8AC", "#E0D3B8", "#D0C2A6", "#EAE1CE", "#D9CCB0" }, Trim = "#EEE6D4", Frame = "#EFEBE0", Foot = "#C9BDA2", Rustic = true, Noble = true, Floor = 3.8f, RoofSet = "copper", RoofHex = "#7F8B94", Shops = 9, Iron = "#1E2124",
                Cell = new Vector4(2.8f, 3.8f, 1, 5.6f), Win = new Vector4(0.62f, 0.3f, 3.0f, 0.26f), Bars = new Vector4(2, 3, 0.05f, 0.1f), Shut = new Vector4(0, 0, 0, 0.16f), Tops = new[] { EuroTop.Mansard }, Balconies = 0.72f, Flowers = 0.06f },
            // The hill, the island and the lanes of the Latin Quarter: older, narrower, plaster and tile.
            ["old paris"] = new EuroLook { Walls = new[] { "#E9DFCC", "#DCCDB0", "#F0E8D8", "#D3BD98", "#E3CFB4", "#C9B79A", "#EBDCC0", "#D9A98C" }, Trim = "#EAE1CF", Frame = "#F2EFE6", Foot = "#B9AC94", Floor = 3.2f, RoofHex = "#9A6A50", Shops = 9, Shutters = new[] { "#5F7C86", "#7A8E7C", "#C9CCC8", "#6B4A3A" },
                Cell = new Vector4(2.5f, 3.2f, 1, 4.4f), Win = new Vector4(0.55f, 0.55f, 2.5f, 0.18f), Bars = new Vector4(2, 3, 0.05f, 0.05f), Shut = new Vector4(0.42f, 4, 0, 0.1f), Tops = new[] { EuroTop.Tiles, EuroTop.Mansard, EuroTop.Tiles }, Balconies = 0.18f, Flowers = 0.26f },
            // London: brown and red brick gone dark with soot, white sash windows, slate behind a parapet.
            ["london brick"] = new EuroLook { Set = "brick", Walls = new[] { "#9A7350", "#8A6446", "#A4553C", "#B08A62", "#7E5A42", "#94493A", "#A67C56", "#8C5040" }, Trim = "#E9E3D5", Frame = "#F6F4EE", Foot = "#D9D3C5", Rustic = true, Floor = 3.4f, RoofSet = "shingle", RoofHex = "#565C64", Shops = 10, Iron = "#17191C",
                Cell = new Vector4(2.7f, 3.4f, 1, 4.6f), Win = new Vector4(0.75f, 0.6f, 2.65f, 0.16f), Bars = new Vector4(2, 4, 0.045f, 0), Shut = new Vector4(0, 0, 0, 0.12f), Tops = new[] { EuroTop.Low, EuroTop.Low, EuroTop.Mansard }, Balconies = 0.05f, Flowers = 0.12f },
            ["london stucco"] = new EuroLook { Walls = new[] { "#F4F1E8", "#EFEBDF", "#F6F3EC", "#EDE6D6", "#F2EEE4", "#E9E6DE", "#F5F0E2", "#EEEAE0" }, Trim = "#FBFAF5", Frame = "#F8F6F0", Foot = "#E6E1D4", Rustic = true, Noble = true, Floor = 3.7f, RoofSet = "shingle", RoofHex = "#5E646C", Shops = 10, Iron = "#17191C",
                Cell = new Vector4(2.8f, 3.7f, 1, 5.2f), Win = new Vector4(0.75f, 0.4f, 2.95f, 0.2f), Bars = new Vector4(2, 4, 0.045f, 0), Shut = new Vector4(0, 0, 0, 0.16f), Tops = new[] { EuroTop.Low, EuroTop.Mansard, EuroTop.Low }, Balconies = 0.42f, Flowers = 0.2f },
            // The big red blocks of flats round Kensington: banded brick and stone, tall gables.
            ["red mansion"] = new EuroLook { Set = "brick", Walls = new[] { "#A8432F", "#B04C36", "#9C3E2E", "#B5563E", "#A34A36", "#983A2A", "#AE5038", "#A04432" }, Trim = "#EFE6D2", Frame = "#F6F2E8", Foot = "#E0D6C0", Rustic = true, Noble = true, Floor = 3.6f, RoofSet = "shingle", RoofHex = "#4E545C", Shops = 10, Iron = "#17191C",
                Cell = new Vector4(3, 3.6f, 1, 5), Win = new Vector4(0.72f, 0.5f, 2.8f, 0.26f), Bars = new Vector4(3, 4, 0.045f, 0), Shut = new Vector4(0, 0, 0, 0.18f), Tops = new[] { EuroTop.Mansard, EuroTop.Gable, EuroTop.Mansard }, Balconies = 0.24f, Flowers = 0.1f },
            // Edinburgh: tall old tenements black with smoke, and the golden terraces the city built when it moved out of them.
            ["old edinburgh"] = new EuroLook { Set = "ashlar", Zoom = 1.2f, Walls = new[] { "#8E8472", "#9C8F78", "#7E766A", "#A3947A", "#867B68", "#93826A", "#766F64", "#A89C84" }, Trim = "#B9AC92", Frame = "#EFEBE0", Foot = "#6E675C", Rustic = true, Floor = 3.2f, RoofSet = "shingle", RoofHex = "#4E545C", Shops = 12, Iron = "#17191C",
                Cell = new Vector4(2.5f, 3.2f, 1, 4.4f), Win = new Vector4(0.72f, 0.6f, 2.5f, 0.18f), Bars = new Vector4(2, 4, 0.045f, 0), Shut = new Vector4(0, 0, 0, 0.12f), Tops = new[] { EuroTop.Gable, EuroTop.Tiles, EuroTop.Gable }, Balconies = 0, Flowers = 0.05f },
            ["georgian stone"] = new EuroLook { Set = "ashlar", Zoom = 1.6f, Walls = new[] { "#CDBE9C", "#C2B28E", "#D6C8A8", "#B9A884", "#CABA96", "#BFAF90", "#D2C2A0", "#C6B898" }, Trim = "#DDD0B4", Frame = "#F6F4EE", Foot = "#B0A184", Rustic = true, Noble = true, Floor = 3.8f, RoofSet = "shingle", RoofHex = "#565C64", Shops = 12, Iron = "#17191C",
                Cell = new Vector4(2.9f, 3.8f, 1, 5), Win = new Vector4(0.82f, 0.5f, 3, 0.18f), Bars = new Vector4(2, 4, 0.045f, 0), Shut = new Vector4(0, 0, 0, 0.14f), Tops = new[] { EuroTop.Low, EuroTop.Low, EuroTop.Tiles }, Balconies = 0.12f, Flowers = 0.08f },
            // The Highlands: rough white harling and pink sandstone under slate.
            ["highland"] = new EuroLook { Walls = new[] { "#F0EDE4", "#E8E2D4", "#C9988A", "#EDE9DE", "#D8C6AE", "#F3F0E8", "#BF8E7E", "#E2DCCE" }, Trim = "#8E8A82", Frame = "#F6F4EE", Foot = "#8A857A", Floor = 3, RoofSet = "shingle", RoofHex = "#4A5058", Shops = 12, Iron = "#17191C",
                Cell = new Vector4(2.8f, 3, 1, 4), Win = new Vector4(0.85f, 0.65f, 2.3f, 0.14f), Bars = new Vector4(2, 4, 0.045f, 0), Shut = new Vector4(0, 0, 0, 0.1f), Tops = new[] { EuroTop.Gable, EuroTop.Tiles, EuroTop.Gable }, Balconies = 0, Flowers = 0.16f },
            // Dublin: Georgian brick with tall white windows, and painted shop streets by the river.
            ["dublin brick"] = new EuroLook { Set = "brick", Walls = new[] { "#A3553F", "#94503C", "#B0664C", "#8C4A38", "#A86048", "#9C5A44", "#B57056", "#8E5542" }, Trim = "#EDE6D6", Frame = "#F8F6F0", Foot = "#C9C2B2", Rustic = true, Noble = true, Floor = 3.8f, RoofSet = "shingle", RoofHex = "#565C64", Shops = 13, Iron = "#17191C",
                Cell = new Vector4(2.9f, 3.8f, 1, 5), Win = new Vector4(0.85f, 0.45f, 3, 0.16f), Bars = new Vector4(2, 4, 0.04f, 0), Shut = new Vector4(0, 0, 0, 0.12f), Tops = new[] { EuroTop.Low, EuroTop.Low, EuroTop.Tiles }, Balconies = 0.1f, Flowers = 0.14f },
            ["dublin paint"] = new EuroLook { Walls = new[] { "#C8473A", "#2F6E8C", "#E2B23E", "#E9E3D2", "#3E7A56", "#B8658A", "#D98A3E", "#6E8FA8" }, Trim = "#F4EFE2", Frame = "#F8F6F0", Foot = "#B9B2A2", Rustic = true, Floor = 3.4f, RoofSet = "shingle", RoofHex = "#565C64", Shops = 13, Iron = "#17191C",
                Cell = new Vector4(2.7f, 3.4f, 1, 4.6f), Win = new Vector4(0.8f, 0.55f, 2.7f, 0.16f), Bars = new Vector4(2, 4, 0.045f, 0), Shut = new Vector4(0, 0, 0, 0.12f), Tops = new[] { EuroTop.Low, EuroTop.Tiles, EuroTop.Mansard }, Balconies = 0.05f, Flowers = 0.34f },
            // The Alps: boards gone brown in the sun over a white foot, carved balconies all along, snow on a wide low roof.
            ["chalet"] = new EuroLook { Set = "siding", Walls = new[] { "#7A5236", "#8A5E3C", "#6B4630", "#94683F", "#5E3E2B", "#A07448", "#7F5638", "#8E6442" }, Trim = "#D9C3A0", Frame = "#F2EADA", Glass = "#BFD0D8", Foot = "#EDE8DE", Floor = 3, RoofSet = "snow", RoofHex = "#EEF2F7", Shops = 9, Shutters = new[] { "#A3262C", "#2F5A3E", "#8A5E3C", "#B3423A" }, Iron = "#5E3E2B",
                Cell = new Vector4(2.6f, 3, 1, 3.8f), Win = new Vector4(0.7f, 0.65f, 2.3f, 0.16f), Bars = new Vector4(2, 3, 0.05f, 0), Life = new Vector4(0.7f, 0.6f, 0.07f, 0), Shut = new Vector4(0.45f, 3, 1, 0.12f), Tops = new[] { EuroTop.Gable, EuroTop.GableOut }, Balconies = 0.6f, Flowers = 0.12f },
            ["alpine hotel"] = new EuroLook { Walls = new[] { "#E9DFC8", "#D9C08E", "#E3CDB0", "#C9D2C6", "#F0E8D8", "#D8A98C", "#E6D6A8", "#CFC4B4" }, Trim = "#F2ECDE", Frame = "#F2EADA", Glass = "#BFD0D8", Foot = "#8E8A84", Rustic = true, Floor = 3.4f, RoofSet = "snow", RoofHex = "#E9EEF4", Shops = 9, Shutters = new[] { "#7A3A2C", "#2F5A3E", "#5E4632", "#3F5F7A" },
                Cell = new Vector4(2.6f, 3.4f, 1, 4.6f), Win = new Vector4(0.65f, 0.5f, 2.65f, 0.2f), Bars = new Vector4(2, 3, 0.05f, 0), Life = new Vector4(0.65f, 0.58f, 0.07f, 0), Shut = new Vector4(0.42f, 4, 0, 0.12f), Tops = new[] { EuroTop.Mansard, EuroTop.Tiles, EuroTop.Gable }, Balconies = 0.44f, Flowers = 0.06f },
            // Tokyo: tiled concrete with a balcony to every flat; glass for the shop palaces and the towers; thin houses full of signs; dark boards and gray tile in the old lanes.
            ["tokyo"] = new EuroLook { Set = "tile", Walls = new[] { "#D8D4CA", "#B9B4AA", "#C9B8A0", "#E6E3DB", "#A8968A", "#9AA3A8", "#D3C4B0", "#8E8780" }, Trim = "#C9C6BE", Frame = "#4A4F54", Glass = "#9FB8C4", Foot = "#77746E", Floor = 3.1f, RoofSet = "copper", RoofHex = "#6A6E72", Shops = 14, Iron = "#8E969C",
                Cell = new Vector4(3.1f, 3.1f, 1, 4.4f), Win = new Vector4(1.02f, 0.3f, 2.5f, 0.12f), Bars = new Vector4(2, 1, 0.05f, 0.08f), Life = new Vector4(0.6f, 0.5f, 0.08f, 0), Shut = new Vector4(0, 0, 0, 0.08f), Tops = new[] { EuroTop.Low, EuroTop.Terrace, EuroTop.Low }, Balconies = 0.5f, Flowers = 0.02f },
            ["tokyo glass"] = new EuroLook { Set = "concrete", Walls = new[] { "#C9CED2", "#7E888E", "#DADDDE", "#5E666C", "#B8B4AC", "#93A0A8", "#E3E4E2", "#6E7278" }, Trim = "#C4C9CC", Frame = "#2E3438", Glass = "#8DB2C4", Foot = "#4E5458", Floor = 3.7f, RoofSet = "copper", RoofHex = "#5E666C", Shops = 14, Iron = "#8E969C",
                Cell = new Vector4(3, 3.7f, 1, 4.8f), Win = new Vector4(1.38f, 0.25f, 3.35f, 0.05f), Bars = new Vector4(2, 1, 0.05f, 0.06f), Life = new Vector4(0.35f, 0.55f, 0.1f, 0), Shut = new Vector4(0, 0, 0, 0.05f), Tops = new[] { EuroTop.Low }, Balconies = 0, Flowers = 0 },
            ["tokyo tower"] = new EuroLook { Set = "concrete", Walls = new[] { "#8E9AA2", "#B9BDBE", "#5E6A72", "#A8A296", "#74828A", "#C9CCCB", "#4E565E", "#9A8E82" }, Trim = "#B4BABD", Frame = "#262B2F", Glass = "#7FA6BA", Foot = "#3E4448", Floor = 3.6f, RoofSet = "copper", RoofHex = "#5E666C", Shops = 14, Iron = "#8E969C",
                Cell = new Vector4(2.4f, 3.6f, 1, 5), Win = new Vector4(1.04f, 0.5f, 3.2f, 0.08f), Bars = new Vector4(1, 1, 0.05f, 0.08f), Life = new Vector4(0.35f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 0, 0, 0.05f), Tops = new[] { EuroTop.Low }, Balconies = 0, Flowers = 0 },
            ["tokyo neon"] = new EuroLook { Set = "tile", Walls = new[] { "#4A4E56", "#C9C4B8", "#8E3A34", "#2F3A4E", "#D8CDB4", "#6E5E52", "#3E4A46", "#B8A48A" }, Trim = "#8E9296", Frame = "#24282C", Glass = "#8FB0C0", Foot = "#2E3236", Floor = 3.4f, RoofSet = "copper", RoofHex = "#4E5458", Shops = 14, Iron = "#5E666C",
                Cell = new Vector4(2.6f, 3.4f, 1, 4.6f), Win = new Vector4(1.12f, 0.3f, 2.75f, 0.08f), Bars = new Vector4(2, 1, 0.05f, 0.06f), Life = new Vector4(0.7f, 0.4f, 0.12f, 0), Shut = new Vector4(0, 0, 0, 0.06f), Tops = new[] { EuroTop.Low }, Balconies = 0.06f, Flowers = 0 },
            ["minka"] = new EuroLook { Set = "siding", Walls = new[] { "#4E3828", "#5E4632", "#3E2E24", "#6E523A", "#E4DCC8", "#544030", "#46362A", "#D8CDB4" }, Trim = "#3A2A1E", Frame = "#2E2018", Glass = "#E9E0C6", Foot = "#7E7A70", Floor = 2.9f, RoofSet = "shingle", RoofHex = "#565E68", Shops = 14, Iron = "#2E2018", Shutters = new[] { "#3A2A1E", "#4E3828", "#5E4632", "#2E2018" },
                Cell = new Vector4(2.7f, 2.9f, 1, 3.6f), Win = new Vector4(0.95f, 0.55f, 2.2f, 0.12f), Bars = new Vector4(5, 1, 0.035f, 0), Life = new Vector4(0.7f, 0.6f, 0.07f, 0), Shut = new Vector4(0, 0, 0, 0.1f), Tops = new[] { EuroTop.Tiles, EuroTop.Tiles, EuroTop.Gable }, Balconies = 0.05f, Flowers = 0.12f },
            // Norrhamn: stone apartment houses in ochre and rust under copper and black tin.
            ["stone town"] = new EuroLook { Walls = new[] { "#D9AE62", "#B9654A", "#E3C689", "#E4D8BE", "#C7906A", "#9FAE94", "#D8B895", "#A8503F" }, Trim = "#EBE4D6", Frame = "#F4F1EA", Glass = "#BFD0D8", Foot = "#9C958B", Rustic = true, Floor = 3.4f, RoofSet = "copper", RoofHex = "#6E9C8A", Shops = 7,
                Cell = new Vector4(2.5f, 3.4f, 1, 4.5f), Win = new Vector4(0.62f, 0.65f, 2.7f, 0.18f), Bars = new Vector4(2, 3, 0.055f, 0.12f), Life = new Vector4(0.6f, 0.55f, 0.07f, 0), Shut = new Vector4(0, 0, 0, 0.16f), Tops = new[] { EuroTop.Mansard, EuroTop.Mansard, EuroTop.Low }, Balconies = 0.09f, Flowers = 0.05f },
            // Gamla Öya: tall narrow houses, gables to the lane, iron anchors.
            ["old town"] = new EuroLook { Walls = new[] { "#D9A552", "#B9593F", "#E8C678", "#C8745A", "#8FA686", "#E7D9BC", "#D8925F", "#A64B39" }, Trim = "#EFE8DA", Frame = "#F4F1EA", Glass = "#BFD0D8", Foot = "#A79F93", Floor = 3.1f, RoofHex = "#8E4A36", Shops = 7,
                Cell = new Vector4(1.75f, 3.1f, 2, 4), Win = new Vector4(0.36f, 0.7f, 2.45f, 0.14f), Bars = new Vector4(2, 3, 0.05f, 0), Life = new Vector4(0.6f, 0.55f, 0.07f, 0), Shut = new Vector4(0, 0, 0, 0.09f), Tops = new[] { EuroTop.GableOut }, Balconies = 0, Flowers = 0.1f },
            // Gothenburg: yellow brick with dark bands and copper; stone feet with two floors of boards on top in Haga.
            ["gothenburg"] = new EuroLook { Set = "brick", Walls = new[] { "#D9B677", "#CFA45E", "#C98E55", "#E3C68E", "#B9774A", "#D6AE6A", "#C2683F", "#DDBB80" }, Trim = "#E6DCC6", Frame = "#F4F1EA", Glass = "#BFD0D8", Foot = "#8E8A86", Rustic = true, Floor = 3.5f, RoofSet = "copper", RoofHex = "#6E9C8A", Shops = 7,
                Cell = new Vector4(2.6f, 3.5f, 1, 4.6f), Win = new Vector4(0.64f, 0.65f, 2.75f, 0.2f), Bars = new Vector4(2, 3, 0.055f, 0.1f), Life = new Vector4(0.6f, 0.55f, 0.07f, 0), Shut = new Vector4(0, 0, 0, 0.17f), Tops = new[] { EuroTop.Mansard, EuroTop.Tiles, EuroTop.Low }, Balconies = 0.14f, Flowers = 0.06f },
            ["haga"] = new EuroLook { Set = "siding", Walls = new[] { "#E3C88A", "#D8DCCB", "#C98F6A", "#EDE6D2", "#B7C2B0", "#D9A96A", "#C4B79A", "#A9604A" }, Trim = "#F3EEE2", Frame = "#F7F5EF", Glass = "#BFD0D8", Foot = "#9C958B", Floor = 3.1f, RoofHex = "#A3523A", Shops = 7,
                Cell = new Vector4(2.3f, 3.1f, 1, 3.6f), Win = new Vector4(0.55f, 0.7f, 2.4f, 0.16f), Bars = new Vector4(2, 3, 0.05f, 0.1f), Life = new Vector4(0.6f, 0.55f, 0.07f, 0), Shut = new Vector4(0, 0, 0, 0.12f), Tops = new[] { EuroTop.Tiles, EuroTop.Gable }, Balconies = 0, Flowers = 0.16f },
            // Malmo: red and yellow brick from Skane's clay, stepped back under tile.
            ["scanian"] = new EuroLook { Set = "brick", Walls = new[] { "#A8523A", "#B9654A", "#D9B06E", "#8E4030", "#C98A5E", "#E0C48E", "#A3492F", "#D1A062" }, Trim = "#E9E0CC", Frame = "#F4F1EA", Glass = "#BFD0D8", Foot = "#8E857A", Floor = 3.3f, RoofHex = "#A84E36", Shops = 7,
                Cell = new Vector4(2.4f, 3.3f, 1, 4.4f), Win = new Vector4(0.58f, 0.65f, 2.6f, 0.18f), Bars = new Vector4(2, 3, 0.055f, 0.08f), Life = new Vector4(0.6f, 0.55f, 0.07f, 0), Shut = new Vector4(0, 0, 0, 0.16f), Tops = new[] { EuroTop.Tiles, EuroTop.Gable, EuroTop.Mansard }, Balconies = 0.1f, Flowers = 0.07f },
            // Copenhagen: plastered merchants' houses in soft colors; along Nyhavn narrow and loud, gable by gable.
            ["danish"] = new EuroLook { Walls = new[] { "#E2C27E", "#D9A07A", "#B9604A", "#E9DDC4", "#C9B79A", "#A9B7A4", "#D8B48E", "#9E4B36" }, Trim = "#F1EBDD", Frame = "#F7F5EF", Glass = "#BFD0D8", Foot = "#8E8579", Floor = 3.3f, RoofHex = "#A3523A", Shops = 7,
                Cell = new Vector4(2.2f, 3.3f, 1, 4.4f), Win = new Vector4(0.56f, 0.6f, 2.65f, 0.17f), Bars = new Vector4(2, 3, 0.05f, 0.09f), Life = new Vector4(0.6f, 0.55f, 0.07f, 0), Shut = new Vector4(0, 0, 0, 0.14f), Tops = new[] { EuroTop.Tiles, EuroTop.Mansard, EuroTop.Tiles }, Balconies = 0.02f, Flowers = 0.06f },
            ["nyhavn"] = new EuroLook { Walls = new[] { "#D9482F", "#F0B429", "#2F6FA8", "#E8743A", "#F4EBD8", "#3E8E7A", "#C23B4A", "#E3A15A" }, Trim = "#FAF6EC", Frame = "#FBFAF5", Glass = "#BFD0D8", Foot = "#6E6862", Floor = 3.1f, RoofHex = "#A84E36", Shops = 7,
                Cell = new Vector4(1.9f, 3.1f, 2, 4), Win = new Vector4(0.44f, 0.65f, 2.5f, 0.15f), Bars = new Vector4(2, 3, 0.05f, 0.08f), Life = new Vector4(0.65f, 0.55f, 0.07f, 0), Shut = new Vector4(0, 0, 0, 0.11f), Tops = new[] { EuroTop.GableOut, EuroTop.Tiles }, Balconies = 0, Flowers = 0.14f },
            // New harbor quarters: smooth plaster and big square panes, flat roofs, a few balconies.
            ["modern"] = new EuroLook { Walls = new[] { "#D9C9A8", "#B9654A", "#8FA39A", "#E3C08A", "#5F6E78", "#C98E6A", "#CFC4AE", "#7E5A48" }, Trim = "#D8D2C6", Frame = "#33383C", Glass = "#A9C2CE", Foot = "#6E6C68", Floor = 3.2f, RoofSet = "copper", RoofHex = "#5E666C", Shops = 7,
                Cell = new Vector4(3.4f, 3.2f, 1, 4.6f), Win = new Vector4(1.15f, 0.35f, 2.75f, 0.04f), Bars = new Vector4(2, 1, 0.05f, 0.12f), Life = new Vector4(0.55f, 0.5f, 0.08f, 0), Shut = new Vector4(0, 0, 0, 0.05f), Tops = new[] { EuroTop.Low }, Balconies = 0.35f, Flowers = 0.05f },
            // Amsterdam: narrow brick houses, nearly all window, white frames, a gable of every shape with a hoist beam in it.
            ["dutch"] = new EuroLook { Set = "brick", Walls = new[] { "#7A4636", "#5E3A30", "#8E5540", "#4E3A34", "#A06A4E", "#6E4438", "#3F3836", "#93604A" }, Trim = "#EDE6D4", Frame = "#F7F5EE", Glass = "#AFC2CC", Foot = "#5E5A56", Floor = 3.3f, RoofHex = "#A3523A", Shops = 15, Iron = "#17191C",
                Cell = new Vector4(1.8f, 3.3f, 2, 4.2f), Win = new Vector4(0.62f, 0.4f, 2.75f, 0.13f), Bars = new Vector4(2, 4, 0.045f, 0), Life = new Vector4(0.65f, 0.55f, 0.07f, 0), Shut = new Vector4(0, 0, 0, 0.12f), Tops = new[] { EuroTop.GableOut }, Balconies = 0, Flowers = 0.12f },
            // Its merchants' houses in pale stone, and the red blocks round the old rings.
            ["dutch stone"] = new EuroLook { Set = "ashlar", Walls = new[] { "#CFC3A6", "#B9AD92", "#D9CFB6", "#A89C84", "#C9B48E", "#BDB5A4", "#D6C39A", "#9E9484" }, Trim = "#EFE8D8", Frame = "#F7F5EE", Glass = "#AFC2CC", Foot = "#6E6A62", Rustic = true, Floor = 3.9f, RoofSet = "shingle", RoofHex = "#4E555E", Shops = 15, Iron = "#17191C",
                Cell = new Vector4(2.3f, 3.9f, 1, 4.6f), Win = new Vector4(0.72f, 0.5f, 3.2f, 0.16f), Bars = new Vector4(2, 4, 0.05f, 0), Life = new Vector4(0.6f, 0.55f, 0.07f, 0), Shut = new Vector4(0, 0, 0, 0.14f), Tops = new[] { EuroTop.Mansard, EuroTop.GableOut, EuroTop.Low }, Balconies = 0.06f, Flowers = 0.08f },
            ["dutch new"] = new EuroLook { Set = "brick", Walls = new[] { "#A0503A", "#B8664A", "#8E4636", "#C98A5E", "#7A4A3C", "#AE5A42", "#D1A062", "#94503C" }, Trim = "#E6DCC6", Frame = "#F4F1EA", Glass = "#AFC2CC", Foot = "#6A625A", Floor = 3.2f, RoofHex = "#8E4A38", Shops = 15, Iron = "#1F2A24",
                Cell = new Vector4(2.6f, 3.2f, 1, 4.4f), Win = new Vector4(0.9f, 0.6f, 2.6f, 0.12f), Bars = new Vector4(3, 3, 0.05f, 0), Life = new Vector4(0.6f, 0.5f, 0.08f, 0), Shut = new Vector4(0, 0, 0, 0.1f), Tops = new[] { EuroTop.Tiles, EuroTop.Low, EuroTop.Mansard }, Balconies = 0.18f, Flowers = 0.1f },
            // Brussels: tall narrow townhouses in cream, brick and grey with a balcony over the door, no two alike.
            ["brussels"] = new EuroLook { Walls = new[] { "#EDE4D0", "#D9CDB6", "#E8DCC0", "#C9BEAC", "#F1EADA", "#D6C09A", "#E0D2BC", "#BFB6A6" }, Trim = "#F4EFE2", Frame = "#F6F2E8", Foot = "#6E7076", Rustic = true, Noble = true, Floor = 3.8f, RoofSet = "shingle", RoofHex = "#4E5660", Shops = 16, Iron = "#17191C",
                Cell = new Vector4(2.1f, 3.8f, 1, 4.6f), Win = new Vector4(0.64f, 0.45f, 3.05f, 0.18f), Bars = new Vector4(2, 3, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.55f, 0.07f, 0), Shut = new Vector4(0, 0, 0, 0.14f), Tops = new[] { EuroTop.Mansard, EuroTop.Mansard, EuroTop.Tiles, EuroTop.GableOut }, Balconies = 0.34f, Flowers = 0.12f },
            // The guild houses: gray-gold stone, all window, a gable like a clock case.
            ["guild"] = new EuroLook { Set = "ashlar", Walls = new[] { "#CDBE9C", "#BDB096", "#D8CBAC", "#B8A888", "#C9BB9E", "#D2C09A", "#AFA48E", "#C6B48C" }, Trim = "#D9B65A", Frame = "#F4EFE2", Glass = "#AFC2CC", Foot = "#6E6A62", Rustic = true, Noble = true, Floor = 4, RoofSet = "shingle", RoofHex = "#4E5660", Shops = 16, Iron = "#17191C",
                Cell = new Vector4(1.7f, 4, 2, 4.8f), Win = new Vector4(0.6f, 0.45f, 3.3f, 0.2f), Bars = new Vector4(2, 5, 0.045f, 0.05f), Life = new Vector4(0.65f, 0.6f, 0.07f, 0), Shut = new Vector4(0, 0, 0, 0.16f), Tops = new[] { EuroTop.GableOut }, Balconies = 0.05f, Flowers = 0.12f },
            // Bruges and old Antwerp: red and ocher brick, some of it washed white, gables like stairs.
            ["flemish"] = new EuroLook { Set = "brick", Walls = new[] { "#A8583E", "#8E4A38", "#C08A5A", "#B5654A", "#D9CDB4", "#9A5B45", "#C9A06A", "#7E4436" }, Trim = "#E3D8BC", Frame = "#F4EFE2", Glass = "#AFC2CC", Foot = "#7E766A", Floor = 3.3f, RoofHex = "#A5523A", Shops = 16, Iron = "#17191C", Shutters = new[] { "#8E2F2A", "#2F4A3A", "#1F3A5E", "#5B4632" },
                Cell = new Vector4(1.9f, 3.3f, 2, 4.2f), Win = new Vector4(0.6f, 0.55f, 2.7f, 0.17f), Bars = new Vector4(2, 4, 0.05f, 0.03f), Life = new Vector4(0.6f, 0.55f, 0.07f, 0), Shut = new Vector4(0.4f, 3, 1, 0.12f), Tops = new[] { EuroTop.GableOut, EuroTop.GableOut, EuroTop.Tiles }, Balconies = 0, Flowers = 0.26f },
            // Belgium's newer streets: brown brick, wide windows, flat tops.
            ["belgian new"] = new EuroLook { Set = "brick", Walls = new[] { "#B8906A", "#9A7A5E", "#C9AE8A", "#A8664A", "#D6CBB6", "#8E6E56", "#BFA07A", "#A39686" }, Trim = "#E6DFD0", Frame = "#2B2F34", Glass = "#AFC2CC", Foot = "#6A6660", Floor = 3.2f, RoofSet = "shingle", RoofHex = "#565C64", Shops = 16, Iron = "#17191C",
                Cell = new Vector4(2.8f, 3.2f, 1, 4.4f), Win = new Vector4(1.02f, 0.6f, 2.6f, 0.14f), Bars = new Vector4(2, 1, 0.05f, 0), Life = new Vector4(0.6f, 0.5f, 0.08f, 0), Shut = new Vector4(0, 0, 0, 0.1f), Tops = new[] { EuroTop.Low, EuroTop.Terrace, EuroTop.Mansard }, Balconies = 0.35f, Flowers = 0.14f },
            // Berlin: tall plaster houses with bay fronts and heavy cornices, gray after a hundred winters or freshly painted.
            ["berlin"] = new EuroLook { Walls = new[] { "#D9CDB2", "#C8B48E", "#B9B2A4", "#E3D6B8", "#C9A98A", "#A9B2A8", "#DCC8A0", "#BFA692" }, Trim = "#ECE4D2", Frame = "#F2EEE4", Foot = "#7E7A74", Rustic = true, Noble = true, Floor = 3.9f, RoofHex = "#A0563E", Shops = 17, Iron = "#1C1E22",
                Cell = new Vector4(2.7f, 3.9f, 1, 4.8f), Win = new Vector4(0.78f, 0.6f, 2.95f, 0.26f), Bars = new Vector4(2, 3, 0.05f, 0.06f), Life = new Vector4(0.6f, 0.5f, 0.08f, 0), Shut = new Vector4(0, 0, 0, 0.18f), Tops = new[] { EuroTop.Tiles, EuroTop.Low, EuroTop.Mansard }, Balconies = 0.42f, Flowers = 0.22f },
            // Prefab blocks and the new city: big even windows, colored panels, flat tops.
            ["berlin new"] = new EuroLook { Set = "concrete", Walls = new[] { "#C9C6BC", "#D8D2C2", "#AEB4B4", "#C9A88A", "#9FB0B4", "#D9C08E", "#B8B0A6", "#C2C8C4" }, Trim = "#E9E6DD", Frame = "#3A3F44", Foot = "#6E6C68", Floor = 3, RoofHex = "#6E6C68", Shops = 17, Iron = "#2A2D31",
                Cell = new Vector4(3, 3, 1, 4.2f), Win = new Vector4(1.15f, 0.8f, 2.3f, 0.1f), Bars = new Vector4(2, 1, 0.05f, 0), Life = new Vector4(0.6f, 0.45f, 0.1f, 0), Shut = new Vector4(0, 0, 0, 0.06f), Tops = new[] { EuroTop.Terrace, EuroTop.Low }, Balconies = 0.5f, Flowers = 0.16f },
            // Kreuzberg: factory brick and worn plaster round deep yards.
            ["kreuzberg"] = new EuroLook { Set = "brick", Walls = new[] { "#B98A5E", "#A0563E", "#C9B48A", "#8E5240", "#C49A6A", "#9A6A50", "#D6C7A2", "#7E5A4A" }, Trim = "#DDD0B4", Frame = "#2F3A38", Foot = "#6A655E", Floor = 3.8f, RoofHex = "#8E4E3A", Shops = 17, Iron = "#1C1E22",
                Cell = new Vector4(2.8f, 3.8f, 2, 4.6f), Win = new Vector4(0.95f, 0.6f, 2.8f, 0.2f), Bars = new Vector4(3, 4, 0.045f, 0), Life = new Vector4(0.6f, 0.45f, 0.1f, 0), Shut = new Vector4(0, 0, 0, 0.14f), Tops = new[] { EuroTop.Low, EuroTop.Tiles, EuroTop.Terrace }, Balconies = 0.2f, Flowers = 0.12f },
            // Hamburg: red and brown brick with white windows and copper on top; white plaster round the lake; the painted houses of St. Pauli.
            ["hanse"] = new EuroLook { Set = "brick", Walls = new[] { "#9A5240", "#8A4638", "#A85E44", "#7A4034", "#B06A4E", "#94503E", "#6E3E34", "#A2583E" }, Trim = "#E4DAC4", Frame = "#F4F1E8", Foot = "#7A756C", Floor = 3.6f, RoofSet = "copper", RoofHex = "#6E9C8A", Shops = 17, Iron = "#1C1E22",
                Cell = new Vector4(2.7f, 3.6f, 1, 4.6f), Win = new Vector4(0.82f, 0.62f, 2.8f, 0.2f), Bars = new Vector4(2, 3, 0.05f, 0.04f), Life = new Vector4(0.6f, 0.5f, 0.08f, 0), Shut = new Vector4(0, 0, 0, 0.16f), Tops = new[] { EuroTop.Low, EuroTop.Mansard, EuroTop.Tiles }, Balconies = 0.16f, Flowers = 0.14f },
            ["hanse white"] = new EuroLook { Walls = new[] { "#F0ECE2", "#E9E4D8", "#F2EFE8", "#E2DED2", "#EEE6D6", "#E6E8E6", "#F1E9DC", "#DDDAD0" }, Trim = "#F8F5EE", Frame = "#FFFFFF", Foot = "#A8A296", Rustic = true, Noble = true, Floor = 4, RoofSet = "copper", RoofHex = "#6E9C8A", Shops = 17, Iron = "#1C1E22",
                Cell = new Vector4(2.8f, 4, 1, 5), Win = new Vector4(0.8f, 0.62f, 3, 0.26f), Bars = new Vector4(2, 3, 0.05f, 0.06f), Life = new Vector4(0.6f, 0.5f, 0.08f, 0), Shut = new Vector4(0, 0, 0, 0.18f), Tops = new[] { EuroTop.Low, EuroTop.Mansard }, Balconies = 0.4f, Flowers = 0.24f },
            ["kiez"] = new EuroLook { Walls = new[] { "#D98A6E", "#E3C77E", "#8FA9A0", "#C9626A", "#E8DCC4", "#6E8AA2", "#B98AA0", "#D9B25E" }, Trim = "#F0E8D6", Frame = "#F4F1E8", Foot = "#5E5A56", Floor = 3.6f, RoofHex = "#8E4E3A", Shops = 17, Iron = "#1C1E22",
                Cell = new Vector4(2.6f, 3.6f, 1, 4.6f), Win = new Vector4(0.82f, 0.6f, 2.8f, 0.24f), Bars = new Vector4(2, 3, 0.05f, 0.04f), Life = new Vector4(0.65f, 0.6f, 0.12f, 0), Shut = new Vector4(0, 0, 0, 0.18f), Tops = new[] { EuroTop.Tiles, EuroTop.Low, EuroTop.Mansard }, Balconies = 0.3f, Flowers = 0.2f },
            // Munich: painted plaster under steep red tiles in the old town, ochre palaces along the avenues.
            ["bavarian"] = new EuroLook { Walls = new[] { "#F0E6D0", "#E8C98A", "#D9B08E", "#C9D2B4", "#E9D6B0", "#B9C6C8", "#E3B8A0", "#F4EEE0" }, Trim = "#FAF6EA", Frame = "#FFFFFF", Foot = "#A89C88", Floor = 3.4f, RoofHex = "#A8492E", Shops = 17, Iron = "#1C1E22", Shutters = new[] { "#3F6A45", "#7A3A2A", "#3E5E74", "#5B4632" },
                Cell = new Vector4(2.6f, 3.4f, 1, 4.4f), Win = new Vector4(0.84f, 0.6f, 2.6f, 0.2f), Bars = new Vector4(2, 3, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.6f, 0.08f, 0), Shut = new Vector4(0.5f, 0.42f, 0.05f, 0.16f), Tops = new[] { EuroTop.Tiles, EuroTop.GableOut }, Balconies = 0.2f, Flowers = 0.7f },
            // The Alps of Bavaria: painted plaster, green shutters, geraniums, tiled roofs wide enough to stack firewood under.
            ["alpine village"] = new EuroLook { Walls = new[] { "#F6F1E4", "#F0E2C4", "#EAD3A6", "#F4EBDA", "#E6CDB0", "#F2E6CC", "#DDE0CC", "#F6EEDC" }, Trim = "#FAF6EA", Frame = "#F6F1E4", Glass = "#A9C4CE", Foot = "#A39A8A", Floor = 3.1f, RoofHex = "#8E4A34", Shops = 17, Iron = "#5E3E2B", Shutters = new[] { "#2F5F3E", "#7A3A2A", "#3F6A45", "#5E4632" },
                Cell = new Vector4(2.6f, 3.1f, 1, 3.9f), Win = new Vector4(0.8f, 0.62f, 2.4f, 0.18f), Bars = new Vector4(2, 3, 0.05f, 0.05f), Life = new Vector4(0.7f, 0.6f, 0.08f, 0), Shut = new Vector4(0.46f, 0.42f, 0.05f, 0.14f), Tops = new[] { EuroTop.Gable, EuroTop.GableOut, EuroTop.GableOut }, Balconies = 0.62f, Flowers = 0.85f },
            // Zermatt: larch the sun has burnt nearly black, stone feet, and hotels with shutters and carved balconies.
            ["walliser chalet"] = new EuroLook { Set = "siding", Walls = new[] { "#5A3823", "#6B4630", "#7A5236", "#4A2E1E", "#8A5E3C", "#5E3E2B", "#6E4A30", "#7F5638" }, Trim = "#D9C3A0", Frame = "#F2EADA", Glass = "#BFD0D8", Foot = "#EDE8DE", Floor = 3, RoofSet = "snow", RoofHex = "#EEF2F7", Shops = 18, Shutters = new[] { "#A3262C", "#2F5A3E", "#8A5E3C", "#B3423A" }, Iron = "#5E3E2B",
                Cell = new Vector4(2.6f, 3, 1, 3.8f), Win = new Vector4(0.7f, 0.65f, 2.3f, 0.16f), Bars = new Vector4(2, 3, 0.05f, 0), Life = new Vector4(0.7f, 0.6f, 0.07f, 0), Shut = new Vector4(0.45f, 3, 1, 0.12f), Tops = new[] { EuroTop.Gable, EuroTop.GableOut }, Balconies = 0.6f, Flowers = 0.12f },
            ["zermatt hotel"] = new EuroLook { Walls = new[] { "#E9DFC8", "#D9C08E", "#E3CDB0", "#C9D2C6", "#F0E8D8", "#D8A98C", "#E6D6A8", "#CFC4B4" }, Trim = "#F2ECDE", Frame = "#F2EADA", Glass = "#BFD0D8", Foot = "#8E8A84", Rustic = true, Floor = 3.4f, RoofSet = "snow", RoofHex = "#E9EEF4", Shops = 18, Shutters = new[] { "#7A3A2C", "#2F5A3E", "#5E4632", "#3F5F7A" },
                Cell = new Vector4(2.6f, 3.4f, 1, 4.6f), Win = new Vector4(0.65f, 0.5f, 2.65f, 0.2f), Bars = new Vector4(2, 3, 0.05f, 0), Life = new Vector4(0.65f, 0.58f, 0.07f, 0), Shut = new Vector4(0.42f, 4, 0, 0.12f), Tops = new[] { EuroTop.Mansard, EuroTop.Tiles, EuroTop.Gable }, Balconies = 0.44f, Flowers = 0.06f },
            // Zurich: pale guild houses with green and gray shutters under steep tiles; gray stone and iron where the banks are.
            ["zurich old"] = new EuroLook { Walls = new[] { "#EFEADB", "#DDE2DC", "#E9D9B8", "#D9C9B4", "#C9D2D0", "#EDE4CE", "#E3C9B0", "#F2EFE6" }, Trim = "#D6CFBE", Frame = "#FFFFFF", Foot = "#9C988C", Floor = 3.3f, RoofHex = "#96503A", Shops = 18, Iron = "#1C1E22", Shutters = new[] { "#3E6A56", "#5E6E78", "#7A3A30", "#4A5A44" },
                Cell = new Vector4(2.5f, 3.3f, 1, 4.2f), Win = new Vector4(0.86f, 0.62f, 2.4f, 0.2f), Bars = new Vector4(2, 3, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.6f, 0.08f, 0), Shut = new Vector4(0.52f, 0.42f, 0.05f, 0.14f), Tops = new[] { EuroTop.Tiles, EuroTop.GableOut, EuroTop.Tiles }, Balconies = 0.1f, Flowers = 0.6f },
            ["zurich grand"] = new EuroLook { Set = "ashlar", Walls = new[] { "#C9C4B4", "#BDBAAE", "#D6CDB8", "#B4B4AE", "#CFC6B0", "#C2BEB4", "#D9D3C4", "#B9B09C" }, Trim = "#E2DCCB", Frame = "#3A3D42", Foot = "#87847A", Rustic = true, Noble = true, Floor = 3.9f, RoofSet = "shingle", RoofHex = "#565C62", Shops = 18, Iron = "#1C1E22",
                Cell = new Vector4(2.9f, 3.9f, 1, 4.9f), Win = new Vector4(0.84f, 0.64f, 2.8f, 0.26f), Bars = new Vector4(2, 2, 0.05f, 0.06f), Life = new Vector4(0.5f, 0.5f, 0.06f, 0), Shut = new Vector4(0, 0, 0, 0.18f), Tops = new[] { EuroTop.Mansard, EuroTop.Mansard, EuroTop.Tiles }, Balconies = 0.35f, Flowers = 0.25f },
            // Vienna: cream, sage and Habsburg yellow with green window frames in the old town; tall stucco palaces under slate on the Ring; low yellow vintners' houses.
            ["vienna old"] = new EuroLook { Walls = new[] { "#F0E6CC", "#E6D2A0", "#DCE0D2", "#E9D9C6", "#D9CDB4", "#F2ECDC", "#E3C99A", "#D6D8CE" }, Trim = "#F4EFE2", Frame = "#F6F2E8", Foot = "#A09888", Rustic = true, Noble = true, Floor = 3.8f, RoofHex = "#8E4A36", Shops = 19, Iron = "#1C1E22",
                Cell = new Vector4(2.8f, 3.8f, 1, 4.8f), Win = new Vector4(0.86f, 0.64f, 2.8f, 0.26f), Bars = new Vector4(2, 3, 0.05f, 0.06f), Life = new Vector4(0.6f, 0.6f, 0.08f, 0), Shut = new Vector4(0, 0, 0, 0.18f), Tops = new[] { EuroTop.Tiles, EuroTop.Mansard, EuroTop.Tiles }, Balconies = 0.12f, Flowers = 0.35f },
            ["vienna grand"] = new EuroLook { Walls = new[] { "#D9CDB2", "#E9DEC4", "#C9BFA8", "#E0CFA4", "#F0E8D6", "#CDC6B4", "#DCC8A0", "#D2CFC2" }, Trim = "#F0E9D8", Frame = "#F2EEE2", Foot = "#928B7C", Rustic = true, Noble = true, Floor = 4.2f, RoofSet = "shingle", RoofHex = "#5A5F64", Shops = 19, Iron = "#1C1E22",
                Cell = new Vector4(3, 4.2f, 1, 5.2f), Win = new Vector4(0.86f, 0.66f, 3.1f, 0.28f), Bars = new Vector4(2, 3, 0.05f, 0.07f), Life = new Vector4(0.55f, 0.55f, 0.07f, 0), Shut = new Vector4(0, 0, 0, 0.2f), Tops = new[] { EuroTop.Mansard, EuroTop.Tiles, EuroTop.Mansard }, Balconies = 0.4f, Flowers = 0.2f },
            ["vienna village"] = new EuroLook { Walls = new[] { "#E9C878", "#F2E6C4", "#E3B868", "#F4F0E4", "#EAD29A", "#D9C08A", "#F0DCB0", "#E6D8BC" }, Trim = "#FAF6EA", Frame = "#3E5E3A", Foot = "#A89E8A", Floor = 3.2f, RoofHex = "#96503A", Shops = 19, Iron = "#1C1E22", Shutters = new[] { "#3E6A46", "#4A5E3A", "#5E4632", "#3E6A46" },
                Cell = new Vector4(2.6f, 3.2f, 1, 4.2f), Win = new Vector4(0.8f, 0.62f, 2.4f, 0.2f), Bars = new Vector4(2, 3, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.6f, 0.1f, 0), Shut = new Vector4(0.6f, 0.42f, 0.05f, 0.14f), Tops = new[] { EuroTop.Tiles, EuroTop.GableOut, EuroTop.Tiles }, Balconies = 0, Flowers = 0.8f },
            // New York: brick with iron stairs down the front, prewar stone, brownstone, and the cast iron of SoHo.
            // Spain. Barcelona's new town has a balcony on every window and a pattern scratched in the plaster; the old one is stone and washing.
            ["barcelona eixample"] = new EuroLook { Walls = new[] { "#E2CFA6", "#D9BE94", "#E8DAB8", "#D0A884", "#C9B79A", "#DDB48E", "#B8C4AC", "#E6D2B4" }, Trim = "#EFE4C8", Frame = "#4A3826", Foot = "#B8A684", Set = "stucco", Floor = 3.9f, RoofSet = "tile", RoofHex = "#B0704C", Shops = 25, Iron = "#1E2A24", Shutters = new[] { "#4E6A56" },
                Cell = new Vector4(3, 3.9f, 1, 4.8f), Win = new Vector4(0.62f, 1.3f, 2.6f, 0.26f), Bars = new Vector4(2, 4, 0.05f, 0.05f), Life = new Vector4(0.5f, 0.55f, 0.08f, 0), Shut = new Vector4(0.42f, 3, 1, 0.15f), Tops = new[] { EuroTop.Terrace, EuroTop.Terrace, EuroTop.Low }, Balconies = 0.86f, Flowers = 0.3f },
            ["barcelona gothic"] = new EuroLook { Walls = new[] { "#C9AE82", "#B89C74", "#D6BE94", "#C49A70", "#A89272", "#D9A878", "#BFA98A", "#CDB48A" }, Trim = "#D9C49C", Frame = "#3E2E20", Foot = "#9A8462", Set = "stucco", Floor = 3.5f, RoofSet = "rooftile", RoofHex = "#A8603E", Shops = 25, Iron = "#22262A", Shutters = new[] { "#5E4A36" },
                Cell = new Vector4(2.9f, 3.5f, 1, 4.2f), Win = new Vector4(0.56f, 1.1f, 2.4f, 0.28f), Bars = new Vector4(2, 3, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.08f, 0), Shut = new Vector4(0.4f, 3, 1, 0.16f), Tops = new[] { EuroTop.Terrace, EuroTop.Low, EuroTop.Terrace }, Balconies = 0.62f, Flowers = 0.42f },
            ["barcelona fisher"] = new EuroLook { Walls = new[] { "#E8D2A0", "#D98E6A", "#8EB4C0", "#F0E4C8", "#D9A84E", "#C97A5E", "#A8C4A8", "#EEDCC0" }, Trim = "#F4ECDA", Frame = "#2E4E6A", Foot = "#C2AE8A", Set = "stucco", Floor = 3.2f, RoofSet = "tile", RoofHex = "#B97A54", Shops = 25, Iron = "#2B3A44", Shutters = new[] { "#2E6E8A" },
                Cell = new Vector4(2.7f, 3.2f, 1, 4f), Win = new Vector4(0.54f, 0.9f, 2.35f, 0.22f), Bars = new Vector4(2, 2, 0.05f, 0.05f), Life = new Vector4(0.65f, 0.5f, 0.1f, 0), Shut = new Vector4(0.4f, 3, 1, 0.14f), Tops = new[] { EuroTop.Terrace, EuroTop.Terrace }, Balconies = 0.7f, Flowers = 0.34f },
            // Madrid: the old middle in ocher and rose with iron balconies, the big street in pale stone, the lower quarter in every color a wall can fade to.
            ["madrid centro"] = new EuroLook { Walls = new[] { "#D9B07A", "#E2C49A", "#C98E6A", "#E8D8B8", "#D4A488", "#CDB890", "#DE9E72", "#EADFC8" }, Trim = "#EFE6D2", Frame = "#3E3226", Foot = "#A8A49A", Set = "stucco", Floor = 3.7f, RoofSet = "rooftile", RoofHex = "#A8623E", Shops = 25, Iron = "#1C1E20", Shutters = new[] { "#5E5A4A" },
                Cell = new Vector4(2.9f, 3.7f, 1, 4.6f), Win = new Vector4(0.6f, 1.2f, 2.7f, 0.22f), Bars = new Vector4(2, 4, 0.05f, 0.05f), Life = new Vector4(0.5f, 0.5f, 0.08f, 0), Shut = new Vector4(0.36f, 3, 1, 0.12f), Tops = new[] { EuroTop.Low, EuroTop.Terrace, EuroTop.Low }, Balconies = 0.9f, Flowers = 0.3f },
            ["madrid gran via"] = new EuroLook { Walls = new[] { "#E6DECB", "#DCD0B6", "#EEE8DA", "#D8C8A8", "#E2D6C2", "#CFC4B0", "#EADCC2", "#DDD6C8" }, Trim = "#F4EFE2", Frame = "#33302C", Foot = "#9A958A", Set = "ashlar", Floor = 3.9f, RoofSet = "rooftile", RoofHex = "#8E5A44", Shops = 25, Iron = "#22262A", Shutters = new[] { "#6E6A60" },
                Cell = new Vector4(3.1f, 3.9f, 1, 5.2f), Win = new Vector4(0.64f, 1.35f, 2.5f, 0.28f), Bars = new Vector4(2, 4, 0.05f, 0.05f), Life = new Vector4(0.45f, 0.55f, 0.06f, 0), Shut = new Vector4(0.2f, 3, 1, 0.1f), Tops = new[] { EuroTop.Terrace, EuroTop.Mansard, EuroTop.Terrace }, Balconies = 0.6f, Flowers = 0.14f },
            ["madrid latina"] = new EuroLook { Walls = new[] { "#D98A5E", "#E4B46A", "#C97A64", "#EADAB4", "#B8C0A4", "#DDA27E", "#E8C890", "#C4A488" }, Trim = "#F0E4CC", Frame = "#4A3222", Foot = "#9E927E", Set = "stucco", Floor = 3.3f, RoofSet = "rooftile", RoofHex = "#B06A42", Shops = 25, Iron = "#23262A", Shutters = new[] { "#4A6A4E" },
                Cell = new Vector4(2.7f, 3.3f, 1, 4.1f), Win = new Vector4(0.56f, 1.0f, 2.35f, 0.24f), Bars = new Vector4(2, 3, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0.42f, 3, 1, 0.16f), Tops = new[] { EuroTop.Low, EuroTop.Gable, EuroTop.Low }, Balconies = 0.78f, Flowers = 0.5f },
            // Seville: whitewash with a yellow hem in the old quarter, ocher and oxblood on the avenues, tiles across the river, bare lime up in the hills.
            ["lisboa"] = new EuroLook { Walls = new[] { "#F2E4B8", "#E8A8A0", "#A8C8D8", "#F6F1E4", "#E9C46A", "#C8D8B8", "#F4EDDC", "#D98E72" }, Trim = "#F2ECDC", Frame = "#2E4A3A", Foot = "#D9D0BC", Set = "stucco", Floor = 3.5f, RoofSet = "rooftile", RoofHex = "#C4623E", Shops = 26, Iron = "#1E2A26", Shutters = new[] { "#2E6E4E" },
                Cell = new Vector4(3f, 3.5f, 1, 4.6f), Win = new Vector4(0.6f, 1.2f, 2.5f, 0.24f), Bars = new Vector4(2, 3, 0.05f, 0.05f), Life = new Vector4(0.55f, 0.5f, 0.08f, 0), Shut = new Vector4(0.34f, 3, 1, 0.14f), Tops = new[] { EuroTop.Low, EuroTop.Low, EuroTop.Mansard }, Balconies = 0.8f, Flowers = 0.34f },
            ["lisboa pombal"] = new EuroLook { Walls = new[] { "#F2D88A", "#F6F1E4", "#EDBE52", "#F0DCC0", "#F4E6B8", "#E9C46A", "#F6F0E0", "#E8CFA0" }, Trim = "#EFE7D4", Frame = "#1F4A3E", Foot = "#D9D0BC", Set = "stucco", Floor = 3.6f, RoofSet = "rooftile", RoofHex = "#C4623E", Shops = 26, Iron = "#1E2A26", Shutters = new[] { "#1F4A3E" },
                Cell = new Vector4(3f, 3.5f, 1, 4.6f), Win = new Vector4(0.6f, 1.2f, 2.5f, 0.24f), Bars = new Vector4(2, 3, 0.05f, 0.05f), Life = new Vector4(0.55f, 0.5f, 0.08f, 0), Shut = new Vector4(0.34f, 3, 1, 0.14f), Tops = new[] { EuroTop.Mansard, EuroTop.Mansard, EuroTop.Low }, Balconies = 0.86f, Flowers = 0.2f },
            ["lisboa chiado"] = new EuroLook { Walls = new[] { "#8FB0C8", "#F4EFE2", "#6E94B8", "#E8D8B0", "#F2E9D6", "#5E8AB0", "#D9A890", "#F6F2E8" }, Trim = "#F2ECDC", Frame = "#23382E", Foot = "#D0C8B6", Set = "stucco", Floor = 3.6f, RoofSet = "rooftile", RoofHex = "#C4623E", Shops = 26, Iron = "#1C2826", Shutters = new[] { "#2E5E6E" },
                Cell = new Vector4(3f, 3.5f, 1, 4.6f), Win = new Vector4(0.6f, 1.2f, 2.5f, 0.24f), Bars = new Vector4(2, 3, 0.05f, 0.05f), Life = new Vector4(0.55f, 0.5f, 0.08f, 0), Shut = new Vector4(0.34f, 3, 1, 0.14f), Tops = new[] { EuroTop.Low, EuroTop.Mansard, EuroTop.Low }, Balconies = 0.84f, Flowers = 0.3f },
            ["lisboa alfama"] = new EuroLook { Walls = new[] { "#F8F5EC", "#F2D06A", "#F6F2E6", "#E8A8A0", "#A8C8D8", "#F9F6EE", "#E9B85A", "#D98E72" }, Trim = "#F2EAD6", Frame = "#2E6E4E", Foot = "#7FA8C4", Set = "stucco", Quiet = true, Floor = 3.1f, RoofSet = "rooftile", RoofHex = "#C4623E", Shops = 26, Iron = "#22302C", Shutters = new[] { "#2E6E4E" },
                Cell = new Vector4(2.9f, 3.1f, 1, 4.4f), Win = new Vector4(0.6f, 1.2f, 2.5f, 0.24f), Bars = new Vector4(2, 3, 0.05f, 0.05f), Life = new Vector4(0.55f, 0.5f, 0.08f, 0), Shut = new Vector4(0.34f, 3, 1, 0.14f), Tops = new[] { EuroTop.Low, EuroTop.GableOut, EuroTop.Low }, Balconies = 0.6f, Flowers = 0.6f },
            ["lisboa nazare"] = new EuroLook { Walls = new[] { "#FAF8F2", "#F8F5EC", "#FBF9F4", "#F4EFE0" }, Trim = "#F2C230", Frame = "#2E5E9E", Foot = "#F2C230", Set = "stucco", Floor = 3.1f, RoofSet = "rooftile", RoofHex = "#C4623E", Shops = 26, Iron = "#2A3238", Shutters = new[] { "#2E7AC8" },
                Cell = new Vector4(2.9f, 3.1f, 1, 4.4f), Win = new Vector4(0.6f, 1.2f, 2.5f, 0.24f), Bars = new Vector4(2, 3, 0.05f, 0.05f), Life = new Vector4(0.55f, 0.5f, 0.08f, 0), Shut = new Vector4(0.34f, 3, 1, 0.14f), Tops = new[] { EuroTop.Low, EuroTop.Terrace, EuroTop.Low }, Balconies = 0.7f, Flowers = 0.36f },
            ["oslo"] = new EuroLook { Walls = new[] { "#D9B27A", "#C98A6A", "#E6D8B4", "#B8C0B4", "#9A5A48", "#E9E2D2", "#A8B4BC", "#D9A86A" }, Trim = "#EFE9DC", Frame = "#3A3228", Foot = "#8E8A82", Set = "stucco", Floor = 3.6f, RoofSet = "shingle", RoofHex = "#54504E", Shops = 27, Iron = "#22262A", Shutters = new[] { "#5A6A66" },
                Cell = new Vector4(3.1f, 3.5f, 1, 4.6f), Win = new Vector4(0.62f, 1.25f, 2.3f, 0.2f), Bars = new Vector4(2, 3, 0.05f, 0.05f), Life = new Vector4(0.55f, 0.5f, 0.06f, 0), Shut = new Vector4(0, 0, 0, 0), Tops = new[] { EuroTop.Mansard, EuroTop.Low, EuroTop.GableOut }, Balconies = 0.4f, Flowers = 0.14f },
            ["oslo karl johan"] = new EuroLook { Walls = new[] { "#E9DFC8", "#D9C9A2", "#CFC8BC", "#E4D2B0", "#C8BEB0", "#EDE6D6" }, Trim = "#F4EFE4", Frame = "#22302C", Foot = "#9A948A", Set = "ashlar", Floor = 3.9f, RoofSet = "shingle", RoofHex = "#4A4E52", Shops = 27, Iron = "#22262A", Shutters = new[] { "#5A6A66" },
                Cell = new Vector4(3.1f, 3.5f, 1, 4.6f), Win = new Vector4(0.62f, 1.25f, 2.3f, 0.2f), Bars = new Vector4(2, 3, 0.05f, 0.05f), Life = new Vector4(0.55f, 0.5f, 0.06f, 0), Shut = new Vector4(0, 0, 0, 0), Tops = new[] { EuroTop.Mansard, EuroTop.Low }, Balconies = 0.3f, Flowers = 0.1f },
            ["oslo frogner"] = new EuroLook { Walls = new[] { "#E6DCC4", "#D2A85E", "#9FB0A0", "#C98A70", "#8FA4B4", "#A8584A", "#E8DFC8", "#B8A27E" }, Trim = "#F6F2E8", Frame = "#F4F1E8", Foot = "#8E8A82", Set = "stucco", Quiet = true, Floor = 3.5f, RoofSet = "shingle", RoofHex = "#5A4A44", Shops = 27, Iron = "#22262A", Shutters = new[] { "#5A6A66" },
                Cell = new Vector4(3.1f, 3.5f, 1, 4.6f), Win = new Vector4(0.62f, 1.25f, 2.3f, 0.2f), Bars = new Vector4(2, 3, 0.05f, 0.05f), Life = new Vector4(0.55f, 0.5f, 0.06f, 0), Shut = new Vector4(0, 0, 0, 0), Tops = new[] { EuroTop.Low, EuroTop.GableOut, EuroTop.Mansard }, Balconies = 0.6f, Flowers = 0.3f },
            ["oslo lokka"] = new EuroLook { Walls = new[] { "#8E4A3A", "#B8624A", "#C99A5A", "#A85A44", "#7A5A4A", "#D9A86A", "#6E7A7A" }, Trim = "#D9D2C2", Frame = "#22262A", Foot = "#6E6A64", Set = "brick", Floor = 3.4f, RoofSet = "shingle", RoofHex = "#4A4644", Shops = 27, Iron = "#22262A", Shutters = new[] { "#5A6A66" },
                Cell = new Vector4(3.1f, 3.5f, 1, 4.6f), Win = new Vector4(0.62f, 1.25f, 2.3f, 0.2f), Bars = new Vector4(2, 3, 0.05f, 0.05f), Life = new Vector4(0.55f, 0.5f, 0.06f, 0), Shut = new Vector4(0, 0, 0, 0), Tops = new[] { EuroTop.Low, EuroTop.Low, EuroTop.GableOut }, Balconies = 0.3f, Flowers = 0.2f },
            ["bergen"] = new EuroLook { Walls = new[] { "#F2F0E8", "#F6F3EA", "#D9A85A", "#EDE8DA", "#A8483A", "#F4F1E8", "#C9D0CC", "#E6C98A" }, Trim = "#F8F6F0", Frame = "#F4F1E8", Foot = "#8E9296", Set = "siding", Floor = 3.2f, RoofSet = "rooftile", RoofHex = "#8E4A3A", Shops = 27, Iron = "#22262A", Shutters = new[] { "#5A6A66" },
                Cell = new Vector4(2.8f, 3.2f, 1, 4.4f), Win = new Vector4(0.6f, 1.15f, 2.2f, 0.14f), Bars = new Vector4(2, 3, 0.05f, 0.05f), Life = new Vector4(0.55f, 0.5f, 0.08f, 0), Shut = new Vector4(0, 0, 0, 0), Tops = new[] { EuroTop.GableOut, EuroTop.Gable, EuroTop.GableOut }, Balconies = 0.1f, Flowers = 0.3f },
            ["bergen torg"] = new EuroLook { Walls = new[] { "#D9D2C2", "#B8BEBC", "#C9A27A", "#E6DFCE", "#A89C8E", "#CFC8BC" }, Trim = "#EFEAE0", Frame = "#2A3238", Foot = "#7E8488", Set = "ashlar", Floor = 3.7f, RoofSet = "shingle", RoofHex = "#4A4E52", Shops = 27, Iron = "#22262A", Shutters = new[] { "#5A6A66" },
                Cell = new Vector4(3.1f, 3.5f, 1, 4.6f), Win = new Vector4(0.62f, 1.25f, 2.3f, 0.2f), Bars = new Vector4(2, 3, 0.05f, 0.05f), Life = new Vector4(0.55f, 0.5f, 0.06f, 0), Shut = new Vector4(0, 0, 0, 0), Tops = new[] { EuroTop.Mansard, EuroTop.GableOut, EuroTop.Low }, Balconies = 0.2f, Flowers = 0.14f },
            ["helsinki"] = new EuroLook { Walls = new[] { "#E8D9B0", "#D9B27A", "#C98A6A", "#B8C4B8", "#D9C4A8", "#A8584A", "#8FA4A8", "#E9DFC8" }, Trim = "#EFE9DC", Frame = "#F4F1E8", Foot = "#8A7A74", Set = "stucco", Floor = 3.5f, RoofSet = "corrugated", RoofHex = "#5E6A66", Shops = 28, Iron = "#22262A", Shutters = new[] { "#5A6A66" },
                Cell = new Vector4(2.9f, 3.4f, 1, 4.6f), Win = new Vector4(0.6f, 1.2f, 2.4f, 0.18f), Bars = new Vector4(2, 3, 0.05f, 0.05f), Life = new Vector4(0.55f, 0.5f, 0.07f, 0), Shut = new Vector4(0, 0, 0, 0), Tops = new[] { EuroTop.Mansard, EuroTop.GableOut, EuroTop.Low }, Balconies = 0.24f, Flowers = 0.16f },
            ["helsinki senaatti"] = new EuroLook { Walls = new[] { "#EBCF7A", "#F0DDA0", "#E4C06A", "#F2EAD0", "#D9C9A2" }, Trim = "#F8F6F0", Frame = "#F8F6F0", Foot = "#9A948C", Set = "stucco", Floor = 3.9f, RoofSet = "corrugated", RoofHex = "#5E8A7A", Shops = 28, Iron = "#22262A", Shutters = new[] { "#5A6A66" },
                Cell = new Vector4(3.1f, 3.5f, 1, 4.6f), Win = new Vector4(0.62f, 1.2f, 2.4f, 0.2f), Bars = new Vector4(2, 3, 0.05f, 0.05f), Life = new Vector4(0.55f, 0.5f, 0.05f, 0), Shut = new Vector4(0, 0, 0, 0), Tops = new[] { EuroTop.Low, EuroTop.Low, EuroTop.Mansard }, Balconies = 0.1f, Flowers = 0.1f },
            ["kiruna"] = new EuroLook { Walls = new[] { "#8E2A20" }, Trim = "#F6F6F2", Frame = "#F6F6F2", Foot = "#6E7072", Set = "siding", Floor = 3.1f, RoofSet = "snow", RoofHex = "#F4F7FA", Shops = 29, Iron = "#22262A", Shutters = new[] { "#5A6A66" },
                Cell = new Vector4(2.8f, 3.2f, 1, 4.4f), Win = new Vector4(0.56f, 1.0f, 2.2f, 0.12f), Bars = new Vector4(2, 2, 0.06f, 0.05f), Life = new Vector4(0.6f, 0.55f, 0.07f, 0), Shut = new Vector4(0, 0, 0, 0), Tops = new[] { EuroTop.GableOut, EuroTop.Gable, EuroTop.GableOut, EuroTop.Mansard }, Balconies = 0.08f, Flowers = 0.2f },
            ["reykjavik"] = new EuroLook { Walls = new[] { "#C8322E", "#F2F0E8", "#2E6EA8", "#F2C230", "#3F7A5A", "#E88A3A", "#8EB4C8", "#22303E", "#D86A5A" }, Trim = "#F6F6F2", Frame = "#F6F6F2", Foot = "#6E7072", Set = "corrugated", Floor = 3.1f, RoofSet = "corrugated", RoofHex = "#7A3A34", Shops = 29, Iron = "#22262A", Shutters = new[] { "#5A6A66" },
                Cell = new Vector4(2.8f, 3.2f, 1, 4.4f), Win = new Vector4(0.56f, 1.0f, 2.2f, 0.12f), Bars = new Vector4(2, 2, 0.06f, 0.05f), Life = new Vector4(0.6f, 0.55f, 0.07f, 0), Shut = new Vector4(0, 0, 0, 0), Tops = new[] { EuroTop.GableOut, EuroTop.Gable, EuroTop.GableOut, EuroTop.Mansard }, Balconies = 0.08f, Flowers = 0.2f },
            ["reykjavik hofn"] = new EuroLook { Walls = new[] { "#22303E", "#F2F0E8", "#2E5E6E", "#8E979C", "#C8322E", "#3A3E44" }, Trim = "#F6F6F2", Frame = "#F6F6F2", Foot = "#6E7072", Set = "corrugated", Floor = 3.1f, RoofSet = "corrugated", RoofHex = "#4A5258", Shops = 29, Iron = "#22262A", Shutters = new[] { "#5A6A66" },
                Cell = new Vector4(3f, 3.2f, 1, 4.4f), Win = new Vector4(0.56f, 1.0f, 2.2f, 0.12f), Bars = new Vector4(2, 2, 0.06f, 0.05f), Life = new Vector4(0.6f, 0.55f, 0.07f, 0), Shut = new Vector4(0, 0, 0, 0), Tops = new[] { EuroTop.GableOut, EuroTop.Low, EuroTop.Gable }, Balconies = 0.08f, Flowers = 0.2f },
            ["athens"] = new EuroLook { Walls = new[] { "#F4F2EC", "#E9E4D6", "#EDE6D2", "#DDE0DE", "#F1E3C8", "#E2D6C4", "#F6F4F0" }, Trim = "#F6F4F0", Frame = "#8E9296", Foot = "#C9C2B2", Set = "stucco", Floor = 3.2f, RoofSet = "stucco", RoofHex = "#D9D2C2", Shops = 30, Iron = "#2A2C2E", Shutters = new[] { "#D9D9D4", "#7A8E6A" },
                Cell = new Vector4(3.4f, 3.3f, 1, 4.2f), Win = new Vector4(0.72f, 0.7f, 2.4f, 0.14f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0.1f, 2, 1, 0.12f), Tops = new[] { EuroTop.Terrace, EuroTop.Terrace, EuroTop.Terrace }, Balconies = 0.96f, Flowers = 0.5f },
            ["athens plaka"] = new EuroLook { Walls = new[] { "#E9C88A", "#F4EFE2", "#D98E6A", "#E2B25E", "#F6F2E8", "#C9705A", "#EAD9B4" }, Trim = "#F6F0E0", Frame = "#2E5A4E", Foot = "#CDBE9E", Set = "stucco", Floor = 3.4f, RoofSet = "rooftile", RoofHex = "#B8653E", Shops = 30, Iron = "#2A2C2E", Shutters = new[] { "#2E5A4E", "#2B6FB4", "#6E3A24" },
                Cell = new Vector4(3f, 3.5f, 1, 4.4f), Win = new Vector4(0.52f, 1.0f, 2.3f, 0.2f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0.32f, 2, 1, 0.12f), Tops = new[] { EuroTop.Low, EuroTop.Low, EuroTop.Terrace }, Balconies = 0.6f, Flowers = 0.7f },
            ["athens neo"] = new EuroLook { Walls = new[] { "#F1DDB0", "#F4F0E6", "#E9C8A8", "#E6D2A2", "#DDE2DC" }, Trim = "#F8F4EA", Frame = "#5A3A28", Foot = "#CDBE9E", Set = "stucco", Floor = 4.0f, RoofSet = "rooftile", RoofHex = "#B8653E", Shops = 30, Iron = "#2A2C2E", Shutters = new[] { "#5A6A5E", "#7A4A34" },
                Cell = new Vector4(3.2f, 4f, 1, 5f), Win = new Vector4(0.46f, 1.1f, 2.9f, 0.22f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0.28f, 2, 1, 0.12f), Tops = new[] { EuroTop.Terrace, EuroTop.Low }, Balconies = 0.7f, Flowers = 0.4f },
            ["santorini"] = new EuroLook { Walls = new[] { "#F6F4EE", "#F8F6F0", "#F4F1E8", "#F6F4EE", "#F3E8D2" }, Trim = "#F8F6F0", Frame = "#2B6FB4", Foot = "#EAE6DA", Set = "stucco", Floor = 3.3f, RoofSet = "stucco", RoofHex = "#F4F1E8", Shops = 30, Iron = "#2A2C2E", Shutters = new[] { "#2B6FB4", "#8FB8D0", "#5E8A6E" },
                Cell = new Vector4(3.6f, 3.4f, 1, 4.2f), Win = new Vector4(0.34f, 0.86f, 2.1f, 0.2f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0.24f, 2, 1, 0.1f), Tops = new[] { EuroTop.Terrace, EuroTop.Terrace, EuroTop.Terrace }, Balconies = 0.35f, Flowers = 0.8f },
            ["dubrovnik"] = new EuroLook { Walls = new[] { "#DDD0B2", "#E4D8BE", "#D6C7A6", "#E0D4B8", "#D9CBAA" }, Trim = "#EFE6D0", Frame = "#4E6E52", Foot = "#C2B495", Set = "ashlar", Floor = 3.4f, RoofSet = "rooftile", RoofHex = "#C9643A", Shops = 31, Iron = "#2A2C2E", Shutters = new[] { "#4E6E52", "#5E7E5A", "#3F5E48" },
                Cell = new Vector4(3f, 3.4f, 1, 4.4f), Win = new Vector4(0.4f, 0.95f, 2.2f, 0.2f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0.28f, 2, 1, 0.1f), Tops = new[] { EuroTop.Tiles, EuroTop.Tiles, EuroTop.Gable }, Balconies = 0.12f, Flowers = 0.7f },
            ["dubrovnik villa"] = new EuroLook { Walls = new[] { "#F4F0E4", "#F1E3C8", "#DDD0B2", "#F6F2E8" }, Trim = "#F6F2E8", Frame = "#4E6E52", Foot = "#C2B495", Set = "stucco", Floor = 3.2f, RoofSet = "rooftile", RoofHex = "#C9643A", Shops = 31, Iron = "#2A2C2E", Shutters = new[] { "#4E6E52", "#2B6FB4", "#5E7E5A" },
                Cell = new Vector4(3.6f, 3.3f, 1, 4.2f), Win = new Vector4(0.44f, 0.9f, 2.2f, 0.2f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0.3f, 2, 1, 0.1f), Tops = new[] { EuroTop.Tiles, EuroTop.Terrace, EuroTop.Tiles }, Balconies = 0.8f, Flowers = 0.8f },
            ["belgrade"] = new EuroLook { Walls = new[] { "#C9BFA8", "#B8AE9C", "#D6CDBA", "#A89E8E", "#C4B08E", "#BDB9B0" }, Trim = "#E4DCC8", Frame = "#4A3A2E", Foot = "#8E8576", Set = "stucco", Floor = 3.5f, RoofSet = "rooftile", RoofHex = "#8E4A36", Shops = 32, Iron = "#2A2C2E", Shutters = new[] { "#4A3A2E" },
                Cell = new Vector4(2.8f, 3.5f, 1, 4.6f), Win = new Vector4(0.46f, 1f, 2.1f, 0.25f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Terrace, EuroTop.Low, EuroTop.Mansard }, Balconies = 0.5f, Flowers = 0.4f },
            ["belgrade grand"] = new EuroLook { Walls = new[] { "#E9DFC6", "#DCC9A2", "#E4D4BE", "#CFC2AE", "#D9C6B4", "#E8E2D2" }, Trim = "#F4EEDC", Frame = "#5A3E2A", Foot = "#A89E8C", Set = "stucco", Floor = 3.8f, RoofSet = "shingle", RoofHex = "#6E7A72", Shops = 32, Iron = "#2A2C2E", Shutters = new[] { "#5A3E2A" },
                Cell = new Vector4(2.6f, 3.8f, 1, 5f), Win = new Vector4(0.48f, 0.95f, 2.5f, 0.35f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Mansard, EuroTop.Low, EuroTop.Mansard }, Balconies = 0.7f, Flowers = 0.5f },
            ["belgrade old"] = new EuroLook { Walls = new[] { "#F2E6C8", "#E8B96A", "#D98A6A", "#F4EEE0", "#A8BFA8", "#E0C48A" }, Trim = "#F6F0E0", Frame = "#5A3A24", Foot = "#A89A84", Set = "stucco", Floor = 3.1f, RoofSet = "rooftile", RoofHex = "#A8503A", Shops = 32, Iron = "#2A2C2E", Shutters = new[] { "#5A3A24", "#3E5E46", "#6E2E2A" },
                Cell = new Vector4(2.6f, 3.1f, 1, 3.6f), Win = new Vector4(0.4f, 0.9f, 1.6f, 0.2f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0.3f, 2, 1, 0.1f), Tops = new[] { EuroTop.Tiles, EuroTop.Tiles, EuroTop.Tiles }, Balconies = 0.1f, Flowers = 0.9f },
            ["belgrade villa"] = new EuroLook { Walls = new[] { "#F4F0E6", "#EFE2C8", "#E4E0D6", "#D9CDB4" }, Trim = "#F8F4EA", Frame = "#3A2E26", Foot = "#B4AA98", Set = "stucco", Floor = 3.4f, RoofSet = "rooftile", RoofHex = "#8E4A36", Shops = 32, Iron = "#2A2C2E", Shutters = new[] { "#3E5E46" },
                Cell = new Vector4(3.2f, 3.4f, 1, 4f), Win = new Vector4(0.5f, 0.9f, 2.1f, 0.2f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Tiles, EuroTop.Tiles, EuroTop.Low }, Balconies = 0.6f, Flowers = 0.6f },
            ["bucharest"] = new EuroLook { Walls = new[] { "#D9CDB4", "#C8BCA4", "#E4DAC4", "#B8AC98", "#CDB896", "#D4C4B4" }, Trim = "#EDE6D4", Frame = "#4A3A2E", Foot = "#948A7A", Set = "stucco", Floor = 3.4f, RoofSet = "copper", RoofHex = "#6E6A66", Shops = 33, Iron = "#2A2C2E", Shutters = new[] { "#4A3A2E" },
                Cell = new Vector4(2.7f, 3.4f, 1, 4.6f), Win = new Vector4(0.46f, 0.95f, 2.1f, 0.25f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Terrace, EuroTop.Mansard, EuroTop.Low }, Balconies = 0.35f, Flowers = 0.4f },
            ["bucharest grand"] = new EuroLook { Walls = new[] { "#EFE6D0", "#E4D6B8", "#DCCDB4", "#F2EADA", "#D9C8A8", "#E8DCC8" }, Trim = "#F8F2E2", Frame = "#4E3A2A", Foot = "#A89E8C", Set = "stucco", Floor = 3.9f, RoofSet = "copper", RoofHex = "#5E6A6E", Shops = 33, Iron = "#2A2C2E", Shutters = new[] { "#4E3A2A" },
                Cell = new Vector4(2.6f, 3.9f, 1, 5f), Win = new Vector4(0.5f, 0.95f, 2.6f, 0.45f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Mansard, EuroTop.Mansard, EuroTop.Low }, Balconies = 0.5f, Flowers = 0.5f },
            ["bucharest old"] = new EuroLook { Walls = new[] { "#E8C88A", "#D9A27A", "#F2E6CC", "#C8B49A", "#E4B8A0", "#B8C4B0", "#D9C06A" }, Trim = "#F6EEDC", Frame = "#4A3224", Foot = "#A09480", Set = "stucco", Floor = 3.3f, RoofSet = "rooftile", RoofHex = "#7A4A3A", Shops = 33, Iron = "#2A2C2E", Shutters = new[] { "#5A3A24", "#3E5E46" },
                Cell = new Vector4(2.5f, 3.3f, 1, 3.8f), Win = new Vector4(0.44f, 0.9f, 2f, 0.4f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Mansard, EuroTop.Tiles, EuroTop.Low }, Balconies = 0.6f, Flowers = 0.7f },
            ["bucharest modern"] = new EuroLook { Walls = new[] { "#D4D2CC", "#C4C0B8", "#E4E2DC", "#B4B8BC" }, Trim = "#F0EEE8", Frame = "#33383C", Foot = "#8E8C88", Set = "stucco", Floor = 3.3f, RoofSet = "gravel", RoofHex = "#5E6266", Shops = 33, Iron = "#2A2C2E", Shutters = new[] { "#33383C" },
                Cell = new Vector4(3f, 3.3f, 1, 4.6f), Win = new Vector4(0.62f, 0.8f, 1.8f, 0.05f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Terrace, EuroTop.Terrace, EuroTop.Terrace }, Balconies = 0.25f, Flowers = 0.2f },
            ["bucharest boulevard"] = new EuroLook { Walls = new[] { "#E6DCC4", "#DED2B8", "#ECE4D0" }, Trim = "#F4EEDE", Frame = "#5A4A3A", Foot = "#B0A690", Set = "stucco", Floor = 3.6f, RoofSet = "gravel", RoofHex = "#8A8478", Shops = 33, Iron = "#2A2C2E", Shutters = new[] { "#5A4A3A" },
                Cell = new Vector4(2.8f, 3.6f, 1, 5.2f), Win = new Vector4(0.5f, 0.9f, 2.3f, 0.3f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Terrace, EuroTop.Terrace, EuroTop.Low }, Balconies = 0.3f, Flowers = 0.2f },
            ["bucharest villa"] = new EuroLook { Walls = new[] { "#F6F0E2", "#F0E2C4", "#E8DCCB", "#F2D8C0" }, Trim = "#FBF6EA", Frame = "#4A3224", Foot = "#B4AA98", Set = "stucco", Floor = 3.4f, RoofSet = "rooftile", RoofHex = "#A8503A", Shops = 33, Iron = "#2A2C2E", Shutters = new[] { "#5A3A24" },
                Cell = new Vector4(3.1f, 3.4f, 1, 4f), Win = new Vector4(0.46f, 0.9f, 2.1f, 0.4f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Tiles, EuroTop.Tiles, EuroTop.Low }, Balconies = 0.6f, Flowers = 0.8f },
            ["bran"] = new EuroLook { Walls = new[] { "#F6F2E6", "#F0DFB4", "#E4C89A", "#C8D4C0", "#EAD0C0" }, Trim = "#FBF8EE", Frame = "#5A3A24", Foot = "#8E8A80", Set = "stucco", Floor = 2.9f, RoofSet = "rooftile", RoofHex = "#8E4632", Shops = 33, Iron = "#2A2C2E", Shutters = new[] { "#5A3A24", "#3E6A46", "#8E2E2A" },
                Cell = new Vector4(2.8f, 2.9f, 1, 3f), Win = new Vector4(0.36f, 0.9f, 1.4f, 0.1f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0.32f, 2, 1, 0.1f), Tops = new[] { EuroTop.Tiles, EuroTop.Gable, EuroTop.Tiles }, Balconies = 0.3f, Flowers = 0.95f },
            ["istanbul"] = new EuroLook { Walls = new[] { "#E4D6BC", "#D8C2A0", "#E8CDB4", "#C8BCA8", "#DCC8A8", "#E8DCC8", "#D4B8A0" }, Trim = "#F0E8D8", Frame = "#4A3A2E", Foot = "#9A907E", Set = "stucco", Floor = 3.2f, RoofSet = "rooftile", RoofHex = "#A24E34", Shops = 34, Iron = "#2A2C2E", Shutters = new[] { "#4A3A2E" },
                Cell = new Vector4(2.6f, 3.2f, 1, 4.2f), Win = new Vector4(0.46f, 0.9f, 2f, 0.3f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Tiles, EuroTop.Terrace, EuroTop.Low }, Balconies = 0.6f, Flowers = 0.5f },
            ["istanbul pera"] = new EuroLook { Walls = new[] { "#DCCFB6", "#C8BCA2", "#E6D8C0", "#CDB49A", "#D8C8B4", "#B8AEA0" }, Trim = "#F2EAD8", Frame = "#4E3A2A", Foot = "#8E8676", Set = "stucco", Floor = 3.8f, RoofSet = "copper", RoofHex = "#6E6A66", Shops = 34, Iron = "#2A2C2E", Shutters = new[] { "#4E3A2A" },
                Cell = new Vector4(2.4f, 3.8f, 1, 4.8f), Win = new Vector4(0.5f, 0.95f, 2.6f, 0.45f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Mansard, EuroTop.Low, EuroTop.Terrace }, Balconies = 0.8f, Flowers = 0.4f },
            ["istanbul balat"] = new EuroLook { Walls = new[] { "#C8486A", "#E8B04A", "#4E8EA8", "#6EA87E", "#D97A4E", "#8E6AA8", "#E8D0B0", "#B84A3A" }, Trim = "#F6F0E2", Frame = "#F4EEE0", Foot = "#8E8474", Set = "stucco", Floor = 3.0f, RoofSet = "rooftile", RoofHex = "#A24E34", Shops = 34, Iron = "#2A2C2E", Shutters = new[] { "#5A3A24", "#2E5E5A" },
                Cell = new Vector4(2.2f, 3f, 1, 3.4f), Win = new Vector4(0.42f, 0.95f, 1.9f, 0.3f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Tiles, EuroTop.Gable, EuroTop.Low }, Balconies = 0.7f, Flowers = 0.9f },
            ["istanbul modern"] = new EuroLook { Walls = new[] { "#DAD4C8", "#C8C0B4", "#E8E2D6", "#B8B4AC", "#D8C4B0" }, Trim = "#F0EEE8", Frame = "#33383C", Foot = "#8E8C88", Set = "stucco", Floor = 3.1f, RoofSet = "gravel", RoofHex = "#5E6266", Shops = 34, Iron = "#2A2C2E", Shutters = new[] { "#33383C" },
                Cell = new Vector4(3f, 3.1f, 1, 4.4f), Win = new Vector4(0.62f, 0.8f, 1.8f, 0.05f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Terrace, EuroTop.Terrace, EuroTop.Tiles }, Balconies = 0.8f, Flowers = 0.3f },
            ["istanbul old"] = new EuroLook { Walls = new[] { "#8E5E42", "#A87A54", "#6E4E3A", "#C8A880", "#9A6A4A", "#D8C0A0" }, Trim = "#EDE2CC", Frame = "#3E2E22", Foot = "#8E8474", Set = "planks", Floor = 3.0f, RoofSet = "rooftile", RoofHex = "#A24E34", Shops = 34, Iron = "#2A2C2E", Shutters = new[] { "#4A3222", "#3E5E46" },
                Cell = new Vector4(2.2f, 3f, 1, 3.4f), Win = new Vector4(0.44f, 0.9f, 1.9f, 0.2f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0.4f, 2, 1, 0.1f), Tops = new[] { EuroTop.Tiles, EuroTop.Tiles, EuroTop.Low }, Balconies = 0.4f, Flowers = 0.7f },
            ["tallinn"] = new EuroLook { Walls = new[] { "#D9CFB8", "#C8B89A", "#8EA8A0", "#D8B48E", "#B8A890", "#E4DCC8" }, Trim = "#F4F0E4", Frame = "#F0ECE0", Foot = "#948A7A", Set = "stucco", Floor = 3.2f, RoofSet = "rooftile", RoofHex = "#6A5A50", Shops = 35, Iron = "#2A2C2E", Shutters = new[] { "#3E5A4A", "#7A4A2E" },
                Cell = new Vector4(2.6f, 3.2f, 1, 4.2f), Win = new Vector4(0.46f, 0.92f, 2.1f, 0.25f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Mansard, EuroTop.Gable, EuroTop.Low }, Balconies = 0.3f, Flowers = 0.4f },
            ["tallinn old"] = new EuroLook { Walls = new[] { "#F0E2BC", "#E8C8A0", "#D8A88A", "#C8D4C0", "#EFEAE0", "#E4B8A8", "#D2C4A4" }, Trim = "#F6F2E8", Frame = "#5A4634", Foot = "#948A7A", Set = "stucco", Floor = 3.1f, RoofSet = "rooftile", RoofHex = "#B0492E", Shops = 35, Iron = "#2A2C2E", Shutters = new[] { "#5A3A24", "#3E5A4A" },
                Cell = new Vector4(2.5f, 3.1f, 1, 4f), Win = new Vector4(0.4f, 0.95f, 1.9f, 0.2f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.GableOut, EuroTop.GableOut, EuroTop.Tiles }, Balconies = 0.02f, Flowers = 0.6f },
            ["riga"] = new EuroLook { Walls = new[] { "#D8CDB2", "#A8B8C4", "#C8AE8A", "#E4D8BE", "#9AA890", "#D2B8A0", "#C8C0AC" }, Trim = "#F6F1E4", Frame = "#5A4636", Foot = "#8E8678", Set = "stucco", Floor = 3.8f, RoofSet = "copper", RoofHex = "#5E6A66", Shops = 36, Iron = "#2A2C2E", Shutters = new[] { "#5A4636" },
                Cell = new Vector4(2.5f, 3.8f, 1, 4.8f), Win = new Vector4(0.5f, 0.95f, 2.6f, 0.5f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Mansard, EuroTop.Mansard, EuroTop.Low }, Balconies = 0.45f, Flowers = 0.3f },
            ["riga old"] = new EuroLook { Walls = new[] { "#E6C890", "#D8A880", "#E8DCC0", "#B8C4A8", "#D9B8A0", "#EAD8A8" }, Trim = "#F4EEDF", Frame = "#4E3A2A", Foot = "#948A7A", Set = "stucco", Floor = 3.2f, RoofSet = "rooftile", RoofHex = "#A8482E", Shops = 36, Iron = "#2A2C2E", Shutters = new[] { "#4A3222", "#2E5E4A" },
                Cell = new Vector4(2.5f, 3.2f, 1, 4.2f), Win = new Vector4(0.46f, 0.92f, 2.1f, 0.25f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.GableOut, EuroTop.Tiles, EuroTop.Gable }, Balconies = 0.05f, Flowers = 0.5f },
            ["vilnius"] = new EuroLook { Walls = new[] { "#F0E0B8", "#E8C890", "#F2EADA", "#D9B08A", "#E4CDB0", "#C8D0B4", "#EED8C8" }, Trim = "#F8F4EA", Frame = "#5A4230", Foot = "#948A7A", Set = "stucco", Floor = 3.3f, RoofSet = "rooftile", RoofHex = "#B4502E", Shops = 37, Iron = "#2A2C2E", Shutters = new[] { "#5A4230", "#3E6A52" },
                Cell = new Vector4(2.7f, 3.3f, 1, 4.4f), Win = new Vector4(0.42f, 0.9f, 2f, 0.3f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Tiles, EuroTop.Tiles, EuroTop.Low }, Balconies = 0.15f, Flowers = 0.6f },
            ["luxembourg"] = new EuroLook { Walls = new[] { "#EFE2C4", "#E4CFA8", "#F2ECDE", "#D9C09A", "#E8D4C0", "#D2CDB8" }, Trim = "#F6F0E0", Frame = "#3E3A36", Foot = "#A08E70", Set = "stucco", Floor = 3.5f, RoofSet = "shingle", RoofHex = "#4A4E56", Shops = 38, Iron = "#2A2C2E", Shutters = new[] { "#3E4E5E", "#5A4634" },
                Cell = new Vector4(2.6f, 3.5f, 1, 4.6f), Win = new Vector4(0.45f, 0.95f, 2.3f, 0.35f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Mansard, EuroTop.Mansard, EuroTop.Gable }, Balconies = 0.3f, Flowers = 0.55f },
            ["bern"] = new EuroLook { Walls = new[] { "#B8B89C", "#A8AA90", "#C4C0A4", "#B0A88E", "#BCBEA8", "#A4A890" }, Trim = "#D4D2BA", Frame = "#4E4A3E", Foot = "#8E907A", Set = "stucco", Floor = 3.4f, RoofSet = "rooftile", RoofHex = "#8A4432", Shops = 39, Iron = "#2A2C2E", Shutters = new[] { "#4E6A52", "#6E3A2E", "#5A6A6E" },
                Cell = new Vector4(2.5f, 3.4f, 1, 4.4f), Win = new Vector4(0.44f, 0.94f, 2.1f, 0.35f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Tiles, EuroTop.Gable, EuroTop.Tiles }, Balconies = 0.25f, Flowers = 0.8f },
            ["vaduz"] = new EuroLook { Walls = new[] { "#F2EBDA", "#E8D8B4", "#EFE2D0", "#DCC8A8", "#F4F0E6", "#E0D0C0" }, Trim = "#F8F4EA", Frame = "#6E4E32", Foot = "#948A7A", Set = "stucco", Floor = 3.1f, RoofSet = "rooftile", RoofHex = "#7E4434", Shops = 40, Iron = "#2A2C2E", Shutters = new[] { "#7A3A2A", "#3E6A4A", "#6E4E32" },
                Cell = new Vector4(2.8f, 3.1f, 1, 4.2f), Win = new Vector4(0.42f, 0.95f, 1.8f, 0.25f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Gable, EuroTop.Gable, EuroTop.Tiles }, Balconies = 0.6f, Flowers = 0.9f },
            ["bratislava"] = new EuroLook { Walls = new[] { "#F0DCA8", "#E8C4A8", "#EFE6D4", "#C8D4B8", "#E4B898", "#D8D0E0", "#F2E4C0" }, Trim = "#FAF6EC", Frame = "#5A4232", Foot = "#948A7A", Set = "stucco", Floor = 3.4f, RoofSet = "rooftile", RoofHex = "#A2482E", Shops = 41, Iron = "#2A2C2E", Shutters = new[] { "#5A4232", "#4E6A5A" },
                Cell = new Vector4(2.6f, 3.4f, 1, 4.4f), Win = new Vector4(0.45f, 0.95f, 2.1f, 0.35f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Tiles, EuroTop.Tiles, EuroTop.Mansard }, Balconies = 0.2f, Flowers = 0.5f },
            ["ljubljana"] = new EuroLook { Walls = new[] { "#F0E0B4", "#E8CCA0", "#F2ECDC", "#D8DCC4", "#EAC4A4", "#E4D8C8", "#D4C8A8" }, Trim = "#FBF8EE", Frame = "#4A3E30", Foot = "#948A7A", Set = "stucco", Floor = 3.5f, RoofSet = "rooftile", RoofHex = "#9E4A34", Shops = 42, Iron = "#2A2C2E", Shutters = new[] { "#4A5E46", "#6E4A32" },
                Cell = new Vector4(2.6f, 3.5f, 1, 4.6f), Win = new Vector4(0.46f, 0.95f, 2.2f, 0.4f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Tiles, EuroTop.Mansard, EuroTop.Tiles }, Balconies = 0.3f, Flowers = 0.65f },
            ["zagreb"] = new EuroLook { Walls = new[] { "#EAD9A8", "#E4BC78", "#DCD4C0", "#C8D0B4", "#E8C8B0", "#D4B48E", "#EFE6D2" }, Trim = "#F6F1E4", Frame = "#5A4636", Foot = "#A89C88", Set = "stucco", Floor = 3.7f, RoofSet = "rooftile", RoofHex = "#A8482E", Shops = 43, Iron = "#2A2C2E", Shutters = new[] { "#4E6A52", "#5A4636" },
                Cell = new Vector4(2.7f, 3.7f, 1.1f, 4.6f), Win = new Vector4(0.46f, 0.95f, 2.2f, 0.35f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Tiles, EuroTop.Mansard, EuroTop.Tiles }, Balconies = 0.35f, Flowers = 0.6f },
            ["sarajevo"] = new EuroLook { Walls = new[] { "#E8D4A4", "#DCC0A0", "#D0D4C0", "#E4CDB4", "#C8B898", "#EDE3CE" }, Trim = "#F4EEDF", Frame = "#5A4232", Foot = "#948A7A", Set = "stucco", Floor = 3.6f, RoofSet = "rooftile", RoofHex = "#A0482E", Shops = 44, Iron = "#2A2C2E", Shutters = new[] { "#5A4232", "#4E5E52" },
                Cell = new Vector4(2.7f, 3.6f, 1.1f, 4.5f), Win = new Vector4(0.46f, 0.95f, 2.1f, 0.35f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Tiles, EuroTop.Mansard, EuroTop.Tiles }, Balconies = 0.35f, Flowers = 0.4f },
            ["sarajevo old"] = new EuroLook { Walls = new[] { "#F2ECDD", "#EDE2C8", "#E6D8BE", "#F4F0E6" }, Trim = "#6E4A32", Frame = "#5A3A26", Foot = "#948A7A", Set = "stucco", Floor = 2.8f, RoofSet = "rooftile", RoofHex = "#A8512F", Shops = 44, Iron = "#2A2C2E", Shutters = new[] { "#5A3A26", "#6E4A32" },
                Cell = new Vector4(2.4f, 2.8f, 1, 3.8f), Win = new Vector4(0.42f, 0.9f, 1.6f, 0.2f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Tiles, EuroTop.Tiles, EuroTop.Gable }, Balconies = 0.3f, Flowers = 0.7f },
            ["podgorica"] = new EuroLook { Walls = new[] { "#EDE6D6", "#E4D2B4", "#D8DCD8", "#E8C8A8", "#CFC4B0", "#F2EEE4" }, Trim = "#F8F5EE", Frame = "#4E4A46", Foot = "#948A7A", Set = "stucco", Floor = 3.3f, RoofSet = "rooftile", RoofHex = "#B4583A", Shops = 45, Iron = "#2A2C2E", Shutters = new[] { "#4E6A6E", "#6E4E3A" },
                Cell = new Vector4(3.0f, 3.3f, 1.2f, 4.4f), Win = new Vector4(0.5f, 0.95f, 2.1f, 0.2f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Low, EuroTop.Tiles, EuroTop.Low }, Balconies = 0.75f, Flowers = 0.6f },
            ["podgorica old"] = new EuroLook { Walls = new[] { "#D8CCB4", "#E4DAC4", "#C8BCA2", "#EDE4D0" }, Trim = "#EFE8D8", Frame = "#5A4232", Foot = "#948A7A", Set = "stucco", Floor = 2.9f, RoofSet = "rooftile", RoofHex = "#B4583A", Shops = 45, Iron = "#2A2C2E", Shutters = new[] { "#4E6A52", "#5A4232" },
                Cell = new Vector4(2.6f, 2.9f, 1, 3.9f), Win = new Vector4(0.4f, 0.9f, 1.7f, 0.2f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Tiles, EuroTop.Tiles, EuroTop.Gable }, Balconies = 0.2f, Flowers = 0.7f },
            ["tirana"] = new EuroLook { Walls = new[] { "#E88A4A", "#F2C230", "#7AB08E", "#D86A6A", "#8AA8D8", "#EFE6D2", "#B87AB8", "#E8D8B0" }, Trim = "#F6F1E6", Frame = "#4E4640", Foot = "#948A7A", Set = "stucco", Floor = 3.2f, RoofSet = "rooftile", RoofHex = "#B0503A", Shops = 46, Iron = "#2A2C2E", Shutters = new[] { "#2E7A5E", "#C8322E", "#1F4E9A" },
                Cell = new Vector4(2.9f, 3.2f, 1.2f, 4.2f), Win = new Vector4(0.48f, 0.95f, 2.0f, 0.2f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Low, EuroTop.Low, EuroTop.Tiles }, Balconies = 0.8f, Flowers = 0.7f },
            ["skopje"] = new EuroLook { Walls = new[] { "#F0EAD8", "#E8D8B8", "#E4DCD0", "#D8C8A8", "#F4F0E6", "#DCD4C4" }, Trim = "#F8F5EC", Frame = "#4E463C", Foot = "#B0A894", Set = "stucco", Floor = 3.5f, RoofSet = "rooftile", RoofHex = "#A84E32", Shops = 47, Iron = "#2A2C2E", Shutters = new[] { "#4E5E52", "#5A4232" },
                Cell = new Vector4(2.8f, 3.5f, 1.2f, 4.6f), Win = new Vector4(0.48f, 0.95f, 2.2f, 0.25f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Low, EuroTop.Tiles, EuroTop.Low }, Balconies = 0.6f, Flowers = 0.5f },
            ["skopje old"] = new EuroLook { Walls = new[] { "#F0E6CC", "#E8D8B4", "#F4F0E4", "#E0C8A0" }, Trim = "#6E4A32", Frame = "#5A3A26", Foot = "#948A7A", Set = "stucco", Floor = 2.8f, RoofSet = "rooftile", RoofHex = "#A8512F", Shops = 47, Iron = "#2A2C2E", Shutters = new[] { "#5A3A26", "#4E5E46" },
                Cell = new Vector4(2.4f, 2.8f, 1, 3.8f), Win = new Vector4(0.42f, 0.9f, 1.6f, 0.2f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Tiles, EuroTop.Tiles, EuroTop.Gable }, Balconies = 0.3f, Flowers = 0.6f },
            ["pristina"] = new EuroLook { Walls = new[] { "#EDE6D8", "#E0A070", "#D8D4C8", "#E8C880", "#C8D0D8", "#D89080", "#F2EEE6" }, Trim = "#F6F3EC", Frame = "#46484C", Foot = "#948A7A", Set = "stucco", Floor = 3.1f, RoofSet = "rooftile", RoofHex = "#A84E36", Shops = 48, Iron = "#2A2C2E", Shutters = new[] { "#4E5E6E", "#6E4E3A" },
                Cell = new Vector4(3.0f, 3.1f, 1.2f, 4.2f), Win = new Vector4(0.5f, 0.95f, 2.0f, 0.2f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Low, EuroTop.Low, EuroTop.Tiles }, Balconies = 0.75f, Flowers = 0.4f },
            ["sofia"] = new EuroLook { Walls = new[] { "#E8D4A0", "#EDE2CC", "#D8C0A0", "#C8D0B8", "#E4B890", "#D4D0C4", "#F0E8D8" }, Trim = "#F6F1E4", Frame = "#54463A", Foot = "#A8A08E", Set = "stucco", Floor = 3.6f, RoofSet = "rooftile", RoofHex = "#A24A32", Shops = 49, Iron = "#2A2C2E", Shutters = new[] { "#4E6A52", "#5A4636" },
                Cell = new Vector4(2.7f, 3.6f, 1.1f, 4.6f), Win = new Vector4(0.46f, 0.95f, 2.2f, 0.3f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Tiles, EuroTop.Mansard, EuroTop.Low }, Balconies = 0.5f, Flowers = 0.45f },
            ["chisinau"] = new EuroLook { Walls = new[] { "#F2ECDC", "#E8DCC0", "#EFE6D0", "#D8DCC8", "#E8D0B0", "#F6F2E8" }, Trim = "#FAF7F0", Frame = "#54483C", Foot = "#B4AC98", Set = "stucco", Floor = 3.4f, RoofSet = "rooftile", RoofHex = "#9E4A34", Shops = 50, Iron = "#2A2C2E", Shutters = new[] { "#3E6A8E", "#5A4636" },
                Cell = new Vector4(2.8f, 3.4f, 1.2f, 4.5f), Win = new Vector4(0.46f, 0.95f, 2.1f, 0.25f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Low, EuroTop.Tiles, EuroTop.Low }, Balconies = 0.5f, Flowers = 0.5f },
            ["valletta"] = new EuroLook { Walls = new[] { "#E8D0A0", "#DCC08C", "#E4C890", "#EAD8B0", "#D8BC88" }, Trim = "#EEDCB4", Frame = "#4E3E2E", Foot = "#C4AA78", Set = "stucco", Floor = 3.7f, RoofSet = "stucco", RoofHex = "#D8BE8E", Shops = 51, Iron = "#2A2C2E", Shutters = new[] { "#1F5E3E", "#1F4E8A", "#8E1F2A", "#2E6E8E", "#C8781E" },
                Cell = new Vector4(2.8f, 3.7f, 1.1f, 4.6f), Win = new Vector4(0.5f, 0.92f, 2.5f, 0.3f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Low, EuroTop.Low, EuroTop.Low }, Balconies = 0.85f, Flowers = 0.3f },
            ["nicosia"] = new EuroLook { Walls = new[] { "#EAD8B0", "#E0C898", "#F2E8D0", "#E8C8A0", "#D8C49C", "#F4EEDC" }, Trim = "#F4E8CC", Frame = "#54402E", Foot = "#C0A67A", Set = "stucco", Floor = 3.4f, RoofSet = "rooftile", RoofHex = "#B4603A", Shops = 52, Iron = "#2A2C2E", Shutters = new[] { "#2E6E9A", "#2E6E4E", "#7A4A2E", "#8E1F2E" },
                Cell = new Vector4(2.8f, 3.4f, 1.1f, 4.4f), Win = new Vector4(0.44f, 0.95f, 2.1f, 0.3f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Low, EuroTop.Tiles, EuroTop.Low }, Balconies = 0.6f, Flowers = 0.6f },
            ["andorra"] = new EuroLook { Walls = new[] { "#C8BEAA", "#A89C88", "#D8D2C4", "#8E8478", "#C0B49E", "#E0D8C8" }, Trim = "#E8E2D4", Frame = "#4A3A2E", Foot = "#7E766A", Set = "stucco", Floor = 3.3f, RoofSet = "shingle", RoofHex = "#4E4E52", Shops = 53, Iron = "#2A2C2E", Shutters = new[] { "#5A3A26", "#3E4E46", "#7A2A1E" },
                Cell = new Vector4(3.0f, 3.3f, 1.2f, 4.4f), Win = new Vector4(0.5f, 0.95f, 2.0f, 0.2f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Tiles, EuroTop.Low, EuroTop.Gable }, Balconies = 0.7f, Flowers = 0.6f },
            ["andorra old"] = new EuroLook { Walls = new[] { "#A89C88", "#9A8E7A", "#B4A890", "#8E8272" }, Trim = "#8A7E6C", Frame = "#4A3222", Foot = "#7E7464", Set = "rock", Floor = 2.9f, RoofSet = "shingle", RoofHex = "#46464A", Shops = 53, Iron = "#2A2C2E", Shutters = new[] { "#5A3A26", "#4A2E1E" },
                Cell = new Vector4(2.8f, 2.9f, 1, 4f), Win = new Vector4(0.36f, 0.9f, 1.5f, 0.2f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Tiles, EuroTop.Gable, EuroTop.Tiles }, Balconies = 0.6f, Flowers = 0.85f },
            ["sanmarino"] = new EuroLook { Walls = new[] { "#DCCCA8", "#D0BC94", "#E4D8BC", "#C8B48C", "#D8C8A4" }, Trim = "#ECE2CA", Frame = "#4A3626", Foot = "#B4A07C", Set = "stucco", Floor = 3.4f, RoofSet = "rooftile", RoofHex = "#B05E3A", Shops = 54, Iron = "#2A2C2E", Shutters = new[] { "#5A3A26", "#3E5E46", "#4A4E3A" },
                Cell = new Vector4(2.8f, 3.4f, 1, 4.4f), Win = new Vector4(0.4f, 0.92f, 1.9f, 0.3f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Tiles, EuroTop.Tiles, EuroTop.Gable }, Balconies = 0.3f, Flowers = 0.8f },
            ["minsk"] = new EuroLook { Walls = new[] { "#EADCB4", "#E4CC98", "#F0E8D0", "#DCC49C", "#E8D0B0", "#D8D8C4" }, Trim = "#F8F4E8", Frame = "#5A4A3A", Foot = "#A89C86", Set = "stucco", Floor = 3.8f, RoofSet = "rooftile", RoofHex = "#8E4A36", Shops = 55, Iron = "#2A2C2E", Shutters = new[] { "#4E5E52", "#6E4E3A" },
                Cell = new Vector4(3.0f, 3.8f, 1.2f, 4.8f), Win = new Vector4(0.46f, 0.95f, 2.3f, 0.3f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Low, EuroTop.Tiles, EuroTop.Low }, Balconies = 0.5f, Flowers = 0.3f },
            ["minsk old"] = new EuroLook { Walls = new[] { "#E8B870", "#D8886A", "#9EB4A0", "#E8D8A8", "#C8A0A0", "#A8BCC8" }, Trim = "#F6F2E6", Frame = "#4E3E30", Foot = "#8E8070", Set = "stucco", Floor = 3f, RoofSet = "rooftile", RoofHex = "#A84E32", Shops = 55, Iron = "#2A2C2E", Shutters = new[] { "#4E5E52", "#5A3A26" },
                Cell = new Vector4(2.6f, 3f, 1, 4f), Win = new Vector4(0.42f, 0.92f, 1.7f, 0.2f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Tiles, EuroTop.Tiles, EuroTop.GableOut }, Balconies = 0.1f, Flowers = 0.6f },
            ["moscow"] = new EuroLook { Walls = new[] { "#EADCB8", "#E8C898", "#F2ECDC", "#D8C8A8", "#E0B090", "#C8D0C0", "#F0D8B0" }, Trim = "#FAF6EA", Frame = "#54463A", Foot = "#A09482", Set = "stucco", Floor = 3.9f, RoofSet = "copper", RoofHex = "#5A6A60", Shops = 56, Iron = "#2A2C2E", Shutters = new[] { "#4E5E52", "#5A4636" },
                Cell = new Vector4(2.9f, 3.9f, 1.2f, 5f), Win = new Vector4(0.46f, 0.95f, 2.4f, 0.3f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Low, EuroTop.Mansard, EuroTop.Tiles }, Balconies = 0.45f, Flowers = 0.3f },
            ["moscow old"] = new EuroLook { Walls = new[] { "#F0C878", "#E8A890", "#A8C4B4", "#F2E8D0", "#D89880", "#B8C8D8" }, Trim = "#FBF8F0", Frame = "#4E3E30", Foot = "#9A8E7C", Set = "stucco", Floor = 3.6f, RoofSet = "copper", RoofHex = "#4E6E5E", Shops = 56, Iron = "#2A2C2E", Shutters = new[] { "#4E5E52", "#5A3A26" },
                Cell = new Vector4(2.7f, 3.6f, 1.1f, 4.6f), Win = new Vector4(0.44f, 0.92f, 2.1f, 0.3f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Tiles, EuroTop.Mansard, EuroTop.Tiles }, Balconies = 0.35f, Flowers = 0.4f },
            ["kyiv"] = new EuroLook { Walls = new[] { "#EEDCB0", "#E4CC9C", "#F2E8CC", "#D8C098", "#E8D0A8", "#C8D4C4" }, Trim = "#FAF5E6", Frame = "#54463A", Foot = "#A89A84", Set = "stucco", Floor = 3.8f, RoofSet = "copper", RoofHex = "#6E7A6A", Shops = 57, Iron = "#2A2C2E", Shutters = new[] { "#4E5E52", "#5A4636" },
                Cell = new Vector4(2.8f, 3.8f, 1.2f, 4.9f), Win = new Vector4(0.46f, 0.95f, 2.3f, 0.3f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Low, EuroTop.Mansard, EuroTop.Tiles }, Balconies = 0.5f, Flowers = 0.45f },
            ["kyiv old"] = new EuroLook { Walls = new[] { "#9EC4C8", "#E8C070", "#F2E8D0", "#D89A80", "#B8CCA8", "#E0B8C0" }, Trim = "#FBF8EE", Frame = "#4E3E30", Foot = "#948672", Set = "stucco", Floor = 3.5f, RoofSet = "copper", RoofHex = "#4E7E62", Shops = 57, Iron = "#2A2C2E", Shutters = new[] { "#4E5E52", "#5A3A26" },
                Cell = new Vector4(2.6f, 3.5f, 1.1f, 4.5f), Win = new Vector4(0.44f, 0.92f, 2f, 0.3f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Tiles, EuroTop.GableOut, EuroTop.Mansard }, Balconies = 0.35f, Flowers = 0.6f },
            ["rio"] = new EuroLook { Walls = new[] { "#F4F1E8", "#E8E2D2", "#DCE4E4", "#F0E4CC", "#E0DCD0", "#D8CCB8" }, Trim = "#FFFFFF", Frame = "#5A6468", Foot = "#8E8A80", Set = "stucco", Floor = 3.1f, RoofSet = "copper", RoofHex = "#8E8A80", Shops = 58, Iron = "#2A2C2E", Shutters = new[] { "#4E6E7A", "#7A8E8A" },
                Cell = new Vector4(3.2f, 3.1f, 1.8f, 4.2f), Win = new Vector4(0.62f, 0.94f, 2.2f, 0.25f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Terrace, EuroTop.Low, EuroTop.Terrace }, Balconies = 0.85f, Flowers = 0.3f },
            ["rio old"] = new EuroLook { Walls = new[] { "#E8A04A", "#D86A5A", "#8EB4C8", "#E8D070", "#B8CCA0", "#E0B0C0", "#F2E8D0" }, Trim = "#FFFFFF", Frame = "#1F5E4A", Foot = "#8E8270", Set = "stucco", Floor = 3.8f, RoofSet = "rooftile", RoofHex = "#B4583A", Shops = 58, Iron = "#2A2C2E", Shutters = new[] { "#1F5E4A", "#2E5E8E", "#8E3A2A" },
                Cell = new Vector4(2.6f, 3.8f, 1.1f, 4.5f), Win = new Vector4(0.44f, 0.92f, 2.4f, 0.3f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Tiles, EuroTop.GableOut, EuroTop.Tiles }, Balconies = 0.55f, Flowers = 0.55f },
            ["vegas"] = new EuroLook { Walls = new[] { "#E8D8BC", "#D8C4A4", "#EADFCB", "#C8B49A", "#D4BCA8" }, Trim = "#F4EAD6", Frame = "#3A3E44", Foot = "#8E8270", Set = "stucco", Floor = 3.4f, RoofSet = "copper", RoofHex = "#8E8478", Shops = 59, Iron = "#2A2C2E", Shutters = new[] { "#6E5A46" },
                Cell = new Vector4(3.4f, 3.4f, 1.6f, 4.4f), Win = new Vector4(0.66f, 0.9f, 1.9f, 0.2f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 0, 1, 0.1f), Tops = new[] { EuroTop.Terrace, EuroTop.Low, EuroTop.Terrace }, Balconies = 0.35f, Flowers = 0.05f },
            ["vegas old"] = new EuroLook { Walls = new[] { "#E0A890", "#8EC4C0", "#F0E0B8", "#D88A6A", "#C8B4D0" }, Trim = "#FFFFFF", Frame = "#3A3E44", Foot = "#8A7E6E", Set = "stucco", Floor = 3.2f, RoofSet = "rooftile", RoofHex = "#9A8A78", Shops = 59, Iron = "#2A2C2E", Shutters = new[] { "#2E7E7A", "#8E3A2A" },
                Cell = new Vector4(3f, 3.2f, 1.5f, 4.2f), Win = new Vector4(0.6f, 0.95f, 1.8f, 0.2f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 0, 1, 0.1f), Tops = new[] { EuroTop.Terrace, EuroTop.Terrace, EuroTop.Low }, Balconies = 0.6f, Flowers = 0.05f },
            ["cancun"] = new EuroLook { Walls = new[] { "#F6F0E2", "#F2D8B0", "#E8B48E", "#BFE0DC", "#F4E6C4" }, Trim = "#FFFFFF", Frame = "#4A3A2E", Foot = "#C8B89A", Set = "stucco", Floor = 3.2f, RoofSet = "rooftile", RoofHex = "#C86A3E", Shops = 60, Iron = "#2A2C2E", Shutters = new[] { "#1F7E8A", "#7A4A2A" },
                Cell = new Vector4(3.1f, 3.2f, 1.5f, 4.2f), Win = new Vector4(0.6f, 0.95f, 2.1f, 0.2f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 1, 1, 0.1f), Tops = new[] { EuroTop.Terrace, EuroTop.Terrace, EuroTop.Low }, Balconies = 0.6f, Flowers = 0.6f },
            ["cancun old"] = new EuroLook { Walls = new[] { "#E0508A", "#F2C230", "#22A0A8", "#E8742E", "#6EB46A", "#8E6AB4" }, Trim = "#FFFFFF", Frame = "#5A3A24", Foot = "#8E5A3A", Set = "stucco", Floor = 3.4f, RoofSet = "rooftile", RoofHex = "#B4583A", Shops = 60, Iron = "#2A2C2E", Shutters = new[] { "#2E5E4A", "#7A2A24", "#1F4E7A" },
                Cell = new Vector4(2.8f, 3.4f, 1.3f, 4.2f), Win = new Vector4(0.5f, 0.95f, 2.3f, 0.25f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Terrace, EuroTop.Low, EuroTop.Tiles }, Balconies = 0.5f, Flowers = 0.8f },
            ["bangkok"] = new EuroLook { Walls = new[] { "#E8E2D4", "#D4DAD8", "#E4CDB0", "#C8D4C4", "#F0E8DA" }, Trim = "#F4F1E8", Frame = "#3A4246", Foot = "#9A9488", Set = "stucco", Floor = 3.3f, RoofSet = "rooftile", RoofHex = "#A8602E", Shops = 61, Iron = "#2A2C2E", Shutters = new[] { "#4E6A5E", "#5A4A3A" },
                Cell = new Vector4(3f, 3.2f, 1.6f, 4.2f), Win = new Vector4(0.62f, 0.95f, 2.1f, 0.2f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 1, 1, 0.1f), Tops = new[] { EuroTop.Terrace, EuroTop.Terrace, EuroTop.Low }, Balconies = 0.24f, Flowers = 0.12f },
            ["bangkok old"] = new EuroLook { Walls = new[] { "#E8C87A", "#D8A88A", "#A8C4B4", "#E4DCC8", "#C88A6E", "#9AB0C4" }, Trim = "#F2E6CC", Frame = "#2E5A4A", Foot = "#8E7E6A", Set = "stucco", Floor = 3.5f, RoofSet = "rooftile", RoofHex = "#B4582E", Shops = 61, Iron = "#2A2C2E", Shutters = new[] { "#2E6A54", "#7A3A24", "#2A5A7A" },
                Cell = new Vector4(2.7f, 3.4f, 1.2f, 4.2f), Win = new Vector4(0.5f, 0.94f, 2.4f, 0.25f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Low, EuroTop.Tiles, EuroTop.Terrace }, Balconies = 0.2f, Flowers = 0.2f },
            ["sydney"] = new EuroLook { Walls = new[] { "#E8E4DA", "#D8DEE0", "#E2CDA8", "#C8D2D4", "#F2EEE4" }, Trim = "#F4F1E8", Frame = "#3A4650", Foot = "#A89C84", Set = "stucco", Floor = 3.4f, RoofSet = "rooftile", RoofHex = "#A8562E", Shops = 62, Iron = "#2A2C2E", Shutters = new[] { "#3E6E6A", "#4A5A6A" },
                Cell = new Vector4(3f, 3.3f, 1.6f, 4.3f), Win = new Vector4(0.62f, 0.95f, 2.2f, 0.2f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 1, 1, 0.1f), Tops = new[] { EuroTop.Terrace, EuroTop.Terrace, EuroTop.Low }, Balconies = 0.6f, Flowers = 0.4f },
            ["sydney old"] = new EuroLook { Walls = new[] { "#E2C89A", "#D8B48A", "#F0E6D2", "#B8C8C4", "#D89A82", "#E8D8E0" }, Trim = "#F8F4EA", Frame = "#1F5A4A", Foot = "#9A8460", Set = "stucco", Floor = 3.6f, RoofSet = "rooftile", RoofHex = "#7E8488", Shops = 62, Iron = "#F2EEE4", Shutters = new[] { "#1F5A4A", "#5A2A3A", "#2A4A6A" },
                Cell = new Vector4(2.7f, 3.4f, 1.2f, 4.2f), Win = new Vector4(0.5f, 0.94f, 2.4f, 0.25f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0, 2, 1, 0.1f), Tops = new[] { EuroTop.Low, EuroTop.Gable, EuroTop.Tiles }, Balconies = 0.9f, Flowers = 0.6f },
            ["porto"] = new EuroLook { Walls = new[] { "#8FAFC4", "#E9C46A", "#F4EFE2", "#B85A3E", "#D9A24A", "#6E94B0", "#E8DCC4", "#A8705A" }, Trim = "#CFC8B8", Frame = "#6E2A24", Foot = "#8E8A82", Set = "stucco", Floor = 3.4f, RoofSet = "rooftile", RoofHex = "#B85A3A", Shops = 26, Iron = "#22262A", Shutters = new[] { "#6E2A24" },
                Cell = new Vector4(3f, 3.5f, 1, 4.6f), Win = new Vector4(0.6f, 1.2f, 2.5f, 0.24f), Bars = new Vector4(2, 3, 0.05f, 0.05f), Life = new Vector4(0.55f, 0.5f, 0.08f, 0), Shut = new Vector4(0.34f, 3, 1, 0.14f), Tops = new[] { EuroTop.Low, EuroTop.GableOut, EuroTop.Low }, Balconies = 0.84f, Flowers = 0.3f },
            ["porto ribeira"] = new EuroLook { Walls = new[] { "#C8463A", "#F2C24A", "#7FA8C8", "#E8803A", "#F4EFE2", "#B85A3E", "#E9B85A", "#5E8AA8" }, Trim = "#D9D2C2", Frame = "#2E4A3A", Foot = "#8E8A82", Set = "stucco", Floor = 3.1f, RoofSet = "rooftile", RoofHex = "#B85A3A", Shops = 26, Iron = "#22262A", Shutters = new[] { "#2E6E4E" },
                Cell = new Vector4(2.8f, 3.1f, 1, 4.4f), Win = new Vector4(0.6f, 1.2f, 2.5f, 0.24f), Bars = new Vector4(2, 3, 0.05f, 0.05f), Life = new Vector4(0.55f, 0.5f, 0.08f, 0), Shut = new Vector4(0.34f, 3, 1, 0.14f), Tops = new[] { EuroTop.Low, EuroTop.GableOut, EuroTop.Low }, Balconies = 0.9f, Flowers = 0.44f },
            ["porto baixa"] = new EuroLook { Walls = new[] { "#D9D2C2", "#C4BCAC", "#E4DCCB", "#B8B0A0", "#E9E2D2", "#CFC6B4" }, Trim = "#EFE9DC", Frame = "#22302C", Foot = "#9A948A", Set = "ashlar", Floor = 3.9f, RoofSet = "rooftile", RoofHex = "#6E4A3E", Shops = 26, Iron = "#22262A", Shutters = new[] { "#5A6A66" },
                Cell = new Vector4(3f, 3.5f, 1, 4.6f), Win = new Vector4(0.6f, 1.2f, 2.5f, 0.24f), Bars = new Vector4(2, 3, 0.05f, 0.05f), Life = new Vector4(0.55f, 0.5f, 0.08f, 0), Shut = new Vector4(0.34f, 3, 1, 0.14f), Tops = new[] { EuroTop.Mansard, EuroTop.Mansard, EuroTop.Low }, Balconies = 0.7f, Flowers = 0.12f },
            ["porto douro"] = new EuroLook { Walls = new[] { "#FAF8F2", "#F6F2E6", "#F9F6EE", "#F2EAD6" }, Trim = "#CFC8B8", Frame = "#6E2A34", Foot = "#A89A84", Set = "stucco", Quiet = true, Floor = 3.1f, RoofSet = "rooftile", RoofHex = "#C4623E", Shops = 26, Iron = "#2A2A28", Shutters = new[] { "#6E2A34" },
                Cell = new Vector4(2.9f, 3.1f, 1, 4.4f), Win = new Vector4(0.6f, 1.2f, 2.5f, 0.24f), Bars = new Vector4(2, 3, 0.05f, 0.05f), Life = new Vector4(0.55f, 0.5f, 0.08f, 0), Shut = new Vector4(0.34f, 3, 1, 0.14f), Tops = new[] { EuroTop.Low, EuroTop.Low }, Balconies = 0.4f, Flowers = 0.3f },
            ["sevilla santa cruz"] = new EuroLook { Walls = new[] { "#F6F1E4", "#F2E4C0", "#F8F5EE", "#E9C06A", "#F4EDDC", "#D9A04A", "#F7F2E8", "#E4B8A0" }, Trim = "#E2A63A", Frame = "#3A4A3A", Foot = "#D9A04A", Set = "stucco", Floor = 3.4f, RoofSet = "rooftile", RoofHex = "#B4714A", Shops = 25, Iron = "#1C2422", Shutters = new[] { "#2E5A44" },
                Cell = new Vector4(2.9f, 3.4f, 1, 4.2f), Win = new Vector4(0.56f, 1.1f, 2.4f, 0.24f), Bars = new Vector4(2, 3, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.1f, 0), Shut = new Vector4(0.3f, 3, 1, 0.14f), Tops = new[] { EuroTop.Terrace, EuroTop.Low, EuroTop.Terrace }, Balconies = 0.6f, Flowers = 0.62f },
            ["sevilla"] = new EuroLook { Walls = new[] { "#F0E2C4", "#D98E52", "#F6F0E2", "#C8A06A", "#E8D2A4", "#B86A50", "#F2E8D4", "#E0B878" }, Trim = "#F6EEDC", Frame = "#3A3228", Foot = "#B49A74", Set = "stucco", Floor = 3.6f, RoofSet = "rooftile", RoofHex = "#AE6A46", Shops = 25, Iron = "#1E2224", Shutters = new[] { "#5A6A4E" },
                Cell = new Vector4(3f, 3.6f, 1, 4.6f), Win = new Vector4(0.6f, 1.2f, 2.5f, 0.24f), Bars = new Vector4(2, 3, 0.05f, 0.05f), Life = new Vector4(0.55f, 0.5f, 0.08f, 0), Shut = new Vector4(0.34f, 3, 1, 0.14f), Tops = new[] { EuroTop.Terrace, EuroTop.Terrace, EuroTop.Low }, Balconies = 0.76f, Flowers = 0.36f },
            ["sevilla triana"] = new EuroLook { Walls = new[] { "#F4EEDF", "#D9B04E", "#7FA8C4", "#F2DCC0", "#C9694A", "#F7F3EA", "#A8C0A0", "#E8C48A" }, Trim = "#2E5EA8", Frame = "#2E4A6A", Foot = "#2E5EA8", Set = "stucco", Floor = 3.3f, RoofSet = "rooftile", RoofHex = "#B4714A", Shops = 25, Iron = "#1E2A32", Shutters = new[] { "#2E5A7A" },
                Cell = new Vector4(2.8f, 3.3f, 1, 4.1f), Win = new Vector4(0.54f, 1.0f, 2.35f, 0.22f), Bars = new Vector4(2, 3, 0.05f, 0.05f), Life = new Vector4(0.65f, 0.5f, 0.12f, 0), Shut = new Vector4(0.36f, 3, 1, 0.14f), Tops = new[] { EuroTop.Terrace, EuroTop.Terrace, EuroTop.Low }, Balconies = 0.72f, Flowers = 0.66f },
            ["sevilla pueblo"] = new EuroLook { Walls = new[] { "#FAF8F2", "#F6F4EC", "#FCFAF6", "#F4F2EA" }, Trim = "#F2EEE2", Frame = "#4A3A2A", Foot = "#E4DCC8", Set = "stucco", Quiet = true, Floor = 3.1f, RoofSet = "rooftile", RoofHex = "#B87A52", Shops = 25, Iron = "#22282A", Shutters = new[] { "#4A6A8A" },
                Cell = new Vector4(3f, 3.1f, 1, 4.2f), Win = new Vector4(0.4f, 0.9f, 2f, 0.28f), Bars = new Vector4(2, 3, 0.06f, 0.05f), Life = new Vector4(0.5f, 0.5f, 0.08f, 0), Shut = new Vector4(0.2f, 3, 1, 0.14f), Tops = new[] { EuroTop.Low, EuroTop.Gable, EuroTop.Low }, Balconies = 0.3f, Flowers = 0.7f },
            // Ibiza: whitewash over whitewash, blue and green shutters, flat roofs; the newer streets are white too, with more glass.
            ["ibiza"] = new EuroLook { Walls = new[] { "#FAF7F0", "#F4EFE4", "#FCFAF6", "#F0E2C8", "#F8F4EC", "#EAD0A8", "#FAF8F2", "#F2D8C4" }, Trim = "#F2ECDE", Frame = "#3A5A6A", Foot = "#D9CDB6", Set = "stucco", Floor = 3.3f, RoofSet = "stucco", RoofHex = "#E4D9C4", Shops = 25, Iron = "#1E2A30", Shutters = new[] { "#2E6E8A" },
                Cell = new Vector4(2.8f, 3.3f, 1, 4.1f), Win = new Vector4(0.52f, 1f, 2.3f, 0.24f), Bars = new Vector4(2, 3, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.12f, 0), Shut = new Vector4(0.36f, 3, 1, 0.14f), Tops = new[] { EuroTop.Terrace }, Balconies = 0.62f, Flowers = 0.6f },
            ["ibiza blanca"] = new EuroLook { Walls = new[] { "#FCFAF6", "#FAF8F2", "#F8F5EE", "#FBF9F4" }, Trim = "#F6F2E8", Frame = "#2E5E7A", Foot = "#EFE8DA", Set = "stucco", Quiet = true, Floor = 3f, RoofSet = "stucco", RoofHex = "#F2ECE0", Shops = 25, Iron = "#22282A", Shutters = new[] { "#2E7A9A" },
                Cell = new Vector4(2.9f, 3f, 1, 4f), Win = new Vector4(0.4f, 0.8f, 1.9f, 0.28f), Bars = new Vector4(2, 3, 0.06f, 0.05f), Life = new Vector4(0.5f, 0.5f, 0.08f, 0), Shut = new Vector4(0.24f, 3, 1, 0.14f), Tops = new[] { EuroTop.Terrace }, Balconies = 0.34f, Flowers = 0.8f },
            ["ibiza moderna"] = new EuroLook { Walls = new[] { "#FAF8F4", "#F2F0EA", "#FCFBF8", "#EDE6DA", "#F6F4EE", "#E6DCC8" }, Trim = "#FFFFFF", Frame = "#4A5660", Foot = "#D2CABC", Set = "stucco", Floor = 3.3f, RoofSet = "stucco", RoofHex = "#E4DED2", Shops = 25, Iron = "#8E989E", Shutters = new[] { "#B9C4C8" },
                Cell = new Vector4(3.4f, 3.3f, 1, 4.6f), Win = new Vector4(0.72f, 0.7f, 2.4f, 0.16f), Bars = new Vector4(2, 1, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.5f, 0.06f, 0), Shut = new Vector4(0.1f, 3, 1, 0.14f), Tops = new[] { EuroTop.Terrace }, Balconies = 0.85f, Flowers = 0.3f },
            ["dubai sand"] = new EuroLook { Walls = new[] { "#D9BC8E", "#C9A878", "#E4CFA8", "#CDB48A", "#DDC49A", "#C4A070", "#E9D8B8", "#D4B07E" }, Trim = "#EFE2C6", Frame = "#5E3E28", Foot = "#B49468", Set = "stucco", Floor = 3.3f, RoofSet = "stucco", RoofHex = "#D2B88E", Shops = 24, Iron = "#5E3E28",
                Cell = new Vector4(2.9f, 3.3f, 1, 4.2f), Win = new Vector4(0.42f, 0.56f, 2.4f, 0.26f), Bars = new Vector4(2, 3, 0.06f, 0.1f), Life = new Vector4(0.4f, 0.6f, 0.08f, 0), Shut = new Vector4(0, 0, 0, 0.14f), Tops = new[] { EuroTop.Terrace, EuroTop.Terrace, EuroTop.Low }, Balconies = 0.16f, Flowers = 0.05f },
            ["dubai villa"] = new EuroLook { Walls = new[] { "#F4F0E6", "#EBDDC4", "#F8F6F0", "#E0CBA8", "#F0E6D4", "#D9C09A", "#EEE8DC", "#E6D2B4" }, Trim = "#FAF7F0", Frame = "#3A3E42", Foot = "#C9B48E", Set = "stucco", Quiet = true, Floor = 3.6f, RoofSet = "stucco", RoofHex = "#E4D6BC", Shops = 24, Iron = "#2B2F33",
                Cell = new Vector4(3.4f, 3.6f, 1, 5f), Win = new Vector4(0.62f, 0.66f, 2.6f, 0.2f), Bars = new Vector4(2, 1, 0.05f, 0.1f), Life = new Vector4(0.5f, 0.6f, 0.08f, 0), Shut = new Vector4(0, 0, 0, 0.14f), Tops = new[] { EuroTop.Terrace, EuroTop.Low }, Balconies = 0.4f, Flowers = 0.18f },
            ["dubai modern"] = new EuroLook { Walls = new[] { "#E9E4D8", "#D9CDB8", "#F2F0EA", "#C9BCA4", "#DCD6CA", "#E4D2B0", "#EFEAE0", "#CFC4B0" }, Trim = "#F6F4EE", Frame = "#22282E", Foot = "#A89C88", Set = "ashlar", Floor = 3.6f, RoofSet = "gravel", RoofHex = "#C9BEA8", Shops = 24, Iron = "#2B2F33",
                Cell = new Vector4(3.1f, 3.6f, 1, 4.8f), Win = new Vector4(0.76f, 0.7f, 2.6f, 0.16f), Bars = new Vector4(2, 1, 0.05f, 0.08f), Life = new Vector4(0.6f, 0.65f, 0.08f, 0), Shut = new Vector4(0, 0, 0, 0.14f), Tops = new[] { EuroTop.Low }, Balconies = 0.5f, Flowers = 0.08f },
            ["ny brick"] = new EuroLook { Walls = new[] { "#8E4C3A", "#A35E44", "#7A4032", "#B07A58", "#9E5240", "#C09A72", "#84503E", "#A86A4E" }, Trim = "#CFC4AE", Frame = "#23282C", Foot = "#8A8072", Set = "brick", Zoom = 1.6f, Floor = 3.4f, RoofSet = "gravel", RoofHex = "#6E6A62", Shops = 23, Iron = "#17191C",
                Cell = new Vector4(2.5f, 3.4f, 1, 4.4f), Win = new Vector4(0.72f, 0.66f, 2.6f, 0.2f), Bars = new Vector4(1, 2, 0.05f, 0.1f), Life = new Vector4(0.6f, 0.65f, 0.08f, 0), Shut = new Vector4(0, 0, 0, 0.14f), Tops = new[] { EuroTop.Low }, Balconies = 0f, Flowers = 0.06f },
            ["ny stone"] = new EuroLook { Walls = new[] { "#CFC6B2", "#C2B8A2", "#D9D0BC", "#B8AE9A", "#D2C4A6", "#C9BEA6", "#BDB5A6", "#DDD4C0" }, Trim = "#E2DACA", Frame = "#2B2F33", Foot = "#9E9686", Set = "ashlar", Rustic = true, Floor = 3.6f, RoofSet = "gravel", RoofHex = "#6E6A62", Shops = 23, Iron = "#17191C",
                Cell = new Vector4(2.7f, 3.6f, 1, 5), Win = new Vector4(0.74f, 0.66f, 2.75f, 0.24f), Bars = new Vector4(1, 2, 0.05f, 0.12f), Life = new Vector4(0.58f, 0.6f, 0.09f, 0), Shut = new Vector4(0, 0, 0, 0.14f), Tops = new[] { EuroTop.Low }, Balconies = 0.02f, Flowers = 0.03f },
            ["ny brownstone"] = new EuroLook { Walls = new[] { "#6E4636", "#7C5140", "#5E3C30", "#8A5E4A", "#744A38", "#6A4438", "#815646", "#63402F" }, Trim = "#8E6652", Frame = "#1F2326", Foot = "#5E3E30", Rustic = true, Floor = 3.7f, RoofSet = "gravel", RoofHex = "#5E5A54", Shops = 23, Iron = "#15171A",
                Cell = new Vector4(2.3f, 3.7f, 1, 4.4f), Win = new Vector4(0.62f, 0.6f, 2.8f, 0.24f), Bars = new Vector4(1, 2, 0.05f, 0.1f), Life = new Vector4(0.62f, 0.7f, 0.08f, 0), Shut = new Vector4(0, 0, 0, 0.14f), Tops = new[] { EuroTop.Low }, Balconies = 0f, Flowers = 0.14f },
            ["ny iron"] = new EuroLook { Walls = new[] { "#EDE8DC", "#D9DCD8", "#C9B48E", "#9FB0B4", "#E9E2CE", "#8E9A94", "#F2EFE6", "#B8A488" }, Trim = "#F4F1E8", Frame = "#1F2326", Foot = "#4A4E52", Rustic = true, Floor = 4f, RoofSet = "gravel", RoofHex = "#6E6A62", Shops = 23, Iron = "#17191C",
                Cell = new Vector4(2.3f, 4, 2, 7), Win = new Vector4(0.3f, 0.5f, 3.4f, 0.4f), Bars = new Vector4(1, 2, 0.05f, 0.14f), Life = new Vector4(0.55f, 0.35f, 0.12f, 0), Shut = new Vector4(0, 0, 0, 0.14f), Tops = new[] { EuroTop.Low }, Balconies = 0f, Flowers = 0.02f },
            // Kraków: merchants' fronts round the biggest square in Europe, the town houses that came with the emperor, Kazimierz with its plaster falling off so prettily, and the gray palaces of Nowa Huta.
            ["krakow old"] = new EuroLook { Walls = new[] { "#E6CFA0", "#D9B48A", "#C98E6E", "#EFE2C8", "#A9B394", "#DDA98E", "#C9B8A0", "#E8C878" }, Trim = "#F4EBDA", Frame = "#5E4430", Foot = "#948878", Noble = true, Floor = 3.7f, RoofHex = "#8E4632", Shops = 22, Iron = "#1C1E22",
                Cell = new Vector4(2.7f, 3.7f, 1, 4.8f), Win = new Vector4(0.84f, 0.62f, 2.5f, 0.24f), Bars = new Vector4(2, 3, 0.05f, 0.06f), Life = new Vector4(0.6f, 0.6f, 0.09f, 0), Shut = new Vector4(0, 0, 0, 0.26f), Tops = new[] { EuroTop.Low, EuroTop.Tiles, EuroTop.Tiles }, Balconies = 0.12f, Flowers = 0.5f },
            ["krakow grand"] = new EuroLook { Walls = new[] { "#D9C29A", "#C9A884", "#E8D9BC", "#B8A08A", "#C4B49A", "#D6B894", "#CDBFA8", "#BFA58E" }, Trim = "#F0E6D2", Frame = "#4E3A2C", Foot = "#8A7E70", Rustic = true, Floor = 3.9f, RoofHex = "#7E4434", Shops = 22, Iron = "#17191C",
                Cell = new Vector4(2.8f, 3.9f, 1, 5), Win = new Vector4(0.86f, 0.62f, 2.8f, 0.26f), Bars = new Vector4(2, 3, 0.05f, 0.07f), Life = new Vector4(0.58f, 0.55f, 0.08f, 0), Shut = new Vector4(0, 0, 0, 0.22f), Tops = new[] { EuroTop.Tiles, EuroTop.Low, EuroTop.Tiles }, Balconies = 0.45f, Flowers = 0.35f },
            ["krakow kazimierz"] = new EuroLook { Walls = new[] { "#C9B08A", "#A88E74", "#D6C2A0", "#9E7A62", "#B8A48E", "#C98E6E", "#8E8272", "#D9CBB0" }, Trim = "#E2D4BA", Frame = "#3E3026", Foot = "#6E6458", Floor = 3.6f, RoofHex = "#7A4636", Shops = 22, Iron = "#15171A",
                Cell = new Vector4(2.7f, 3.6f, 1, 4.6f), Win = new Vector4(0.8f, 0.62f, 2.4f, 0.26f), Bars = new Vector4(2, 3, 0.05f, 0.06f), Life = new Vector4(0.6f, 0.5f, 0.07f, 0), Shut = new Vector4(0, 0, 0, 0.34f), Tops = new[] { EuroTop.Tiles, EuroTop.Low, EuroTop.Tiles }, Balconies = 0.4f, Flowers = 0.4f },
            ["krakow huta"] = new EuroLook { Walls = new[] { "#C4BCAC", "#CFC6B4", "#B8AFA0", "#D4CAB4", "#BDB4A6", "#C9C0AE", "#AFA698", "#D0C4AA" }, Trim = "#DCD6C6", Frame = "#4A4440", Foot = "#8A8478", Rustic = true, Floor = 3.7f, RoofHex = "#8E5A44", Shops = 22, Iron = "#1C1E22",
                Cell = new Vector4(2.9f, 3.7f, 1, 4.9f), Win = new Vector4(0.84f, 0.62f, 2.5f, 0.22f), Bars = new Vector4(2, 2, 0.05f, 0.05f), Life = new Vector4(0.55f, 0.5f, 0.07f, 0), Shut = new Vector4(0, 0, 0, 0.18f), Tops = new[] { EuroTop.Tiles, EuroTop.Low, EuroTop.Tiles }, Balconies = 0.35f, Flowers = 0.2f },
            // Warsaw: painted merchants' houses put back stone by stone, pale palaces on the Royal Route, square-shouldered stone from the fifties, and dark brick over the river that nobody bombed.
            ["warsaw old"] = new EuroLook { Walls = new[] { "#D99A5E", "#C9705A", "#E8C878", "#8FA68A", "#D9C2A0", "#B5574A", "#E3B18E", "#7E98A0" }, Trim = "#F2E8D2", Frame = "#5E3E2A", Foot = "#8E8272", Floor = 3.3f, RoofHex = "#9A4A34", Shops = 22, Iron = "#1C1E22",
                Cell = new Vector4(2.5f, 3.3f, 1, 4.6f), Win = new Vector4(0.8f, 0.62f, 2.2f, 0.22f), Bars = new Vector4(2, 3, 0.05f, 0.06f), Life = new Vector4(0.6f, 0.6f, 0.09f, 0), Shut = new Vector4(0, 0, 0, 0.3f), Tops = new[] { EuroTop.GableOut, EuroTop.Tiles, EuroTop.Tiles }, Balconies = 0.05f, Flowers = 0.6f },
            ["warsaw royal"] = new EuroLook { Walls = new[] { "#EFE0C0", "#E8C98E", "#F2EBDC", "#DDB99A", "#D3DCD4", "#E6D3B4", "#F0E4C8", "#D9C7A8" }, Trim = "#FAF6EC", Frame = "#6E5640", Foot = "#A89C88", Noble = true, Floor = 3.9f, RoofHex = "#8E4632", Shops = 22, Iron = "#1C1E22",
                Cell = new Vector4(2.9f, 3.9f, 1, 5), Win = new Vector4(0.86f, 0.62f, 2.8f, 0.26f), Bars = new Vector4(2, 3, 0.05f, 0.07f), Life = new Vector4(0.55f, 0.55f, 0.08f, 0), Shut = new Vector4(0, 0, 0, 0.22f), Tops = new[] { EuroTop.Tiles, EuroTop.Low, EuroTop.Tiles }, Balconies = 0.35f, Flowers = 0.35f },
            ["warsaw stone"] = new EuroLook { Walls = new[] { "#C9C2B4", "#D6CCB8", "#BDB6AA", "#CFC4AE", "#C4BBAA", "#D9D2C4", "#B8B0A2", "#CBBFA6" }, Trim = "#E2DCCE", Frame = "#4A4642", Foot = "#7E786E", Rustic = true, Floor = 3.8f, RoofHex = "#6E5E52", Shops = 22, Iron = "#1C1E22",
                Cell = new Vector4(2.9f, 3.8f, 1, 5), Win = new Vector4(0.86f, 0.62f, 2.7f, 0.22f), Bars = new Vector4(2, 2, 0.05f, 0.05f), Life = new Vector4(0.55f, 0.5f, 0.07f, 0), Shut = new Vector4(0, 0, 0, 0.2f), Tops = new[] { EuroTop.Low, EuroTop.Low, EuroTop.Tiles }, Balconies = 0.45f, Flowers = 0.15f },
            ["warsaw praga"] = new EuroLook { Walls = new[] { "#8E4A38", "#A8907A", "#7A4436", "#B09A80", "#9E5642", "#8A7A6C", "#A85E48", "#7E6E62" }, Trim = "#C9B79A", Frame = "#3E3228", Foot = "#5E564E", Floor = 3.8f, RoofHex = "#4E3A34", Shops = 22, Iron = "#15171A",
                Cell = new Vector4(2.8f, 3.8f, 1, 4.6f), Win = new Vector4(0.8f, 0.62f, 2.6f, 0.26f), Bars = new Vector4(2, 3, 0.05f, 0.06f), Life = new Vector4(0.6f, 0.5f, 0.06f, 0), Shut = new Vector4(0, 0, 0, 0.3f), Tops = new[] { EuroTop.Tiles, EuroTop.Low, EuroTop.Tiles }, Balconies = 0.55f, Flowers = 0.3f },
            // Budapest: great apartment houses in sand, ochre and smoke with iron balconies and a tower on the corner; low painted houses on Castle Hill; villas on the Rose Hill.
            ["budapest grand"] = new EuroLook { Walls = new[] { "#D6C39C", "#C9A66E", "#E2D5B8", "#B9AD98", "#D8B9A0", "#E6CF94", "#BFC3B4", "#C7B29A" }, Trim = "#EFE6D2", Frame = "#5E4630", Foot = "#8A7F70", Rustic = true, Noble = true, Floor = 4.3f, RoofHex = "#7E3E2E", Shops = 21, Iron = "#1C1E22",
                Cell = new Vector4(3, 4.3f, 1, 5.3f), Win = new Vector4(0.88f, 0.66f, 3.2f, 0.28f), Bars = new Vector4(2, 3, 0.05f, 0.07f), Life = new Vector4(0.55f, 0.55f, 0.07f, 0), Shut = new Vector4(0, 0, 0, 0.26f), Tops = new[] { EuroTop.Mansard, EuroTop.Tiles, EuroTop.GableOut }, Balconies = 0.6f, Flowers = 0.2f },
            ["budapest castle"] = new EuroLook { Walls = new[] { "#E8C878", "#E3B79A", "#C8D2BE", "#F0E4CC", "#D99E72", "#D3DCE0", "#EAD79C", "#E6C9C0" }, Trim = "#FAF6EC", Frame = "#F8F4EA", Foot = "#A89C88", Floor = 3.5f, RoofHex = "#A04A32", Shops = 21, Iron = "#1C1E22",
                Cell = new Vector4(2.9f, 3.5f, 1, 4.4f), Win = new Vector4(0.8f, 0.6f, 2.5f, 0.24f), Bars = new Vector4(2, 3, 0.05f, 0.06f), Life = new Vector4(0.6f, 0.6f, 0.08f, 0), Shut = new Vector4(0, 0, 0, 0.18f), Tops = new[] { EuroTop.Tiles, EuroTop.Tiles, EuroTop.GableOut }, Balconies = 0.05f, Flowers = 0.5f },
            ["budapest villa"] = new EuroLook { Walls = new[] { "#F2EAD6", "#E8D8AE", "#D9E0D4", "#EFD9C4", "#F4F1E8", "#DDCDB0", "#E9DDA8", "#E0D8CC" }, Trim = "#FAF6EC", Frame = "#4E3A2A", Foot = "#A09480", Floor = 3.3f, RoofHex = "#8E4430", Shops = 21, Iron = "#1C1E22",
                Cell = new Vector4(2.9f, 3.3f, 1, 4.3f), Win = new Vector4(0.86f, 0.62f, 2.5f, 0.2f), Bars = new Vector4(2, 2, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.6f, 0.1f, 0), Shut = new Vector4(0, 0, 0, 0.12f), Tops = new[] { EuroTop.Tiles, EuroTop.GableOut, EuroTop.Tiles }, Balconies = 0.3f, Flowers = 0.6f },
            // Prague: butter, rose and sea-green baroque under steep red tiles; heavy sandstone apartment houses with towers on the corners; plaster villas on the hills.
            ["prague old"] = new EuroLook { Walls = new[] { "#F0DFA8", "#E8C4B4", "#CFDCC4", "#F2E8D0", "#E3B98E", "#D6DEE2", "#EBD08A", "#E9D9CC" }, Trim = "#F6F0E2", Frame = "#F8F4EA", Foot = "#9C8E78", Rustic = true, Noble = true, Floor = 3.6f, RoofHex = "#A24E34", Shops = 20, Iron = "#1C1E22",
                Cell = new Vector4(2.6f, 3.6f, 1, 4.7f), Win = new Vector4(0.84f, 0.62f, 2.7f, 0.26f), Bars = new Vector4(2, 3, 0.05f, 0.06f), Life = new Vector4(0.6f, 0.6f, 0.08f, 0), Shut = new Vector4(0, 0, 0, 0.22f), Tops = new[] { EuroTop.Tiles, EuroTop.GableOut, EuroTop.Tiles }, Balconies = 0.06f, Flowers = 0.4f },
            ["prague grand"] = new EuroLook { Walls = new[] { "#D9C8A4", "#E3CFA0", "#C9B490", "#DCC4B0", "#CBD2C0", "#E9DEC2", "#D3B08C", "#C6C8C6" }, Trim = "#EFE4CC", Frame = "#EDE4D2", Foot = "#8C7E68", Rustic = true, Noble = true, Floor = 4.1f, RoofHex = "#93472F", Shops = 20, Iron = "#1C1E22",
                Cell = new Vector4(2.9f, 4.1f, 1, 5.1f), Win = new Vector4(0.86f, 0.66f, 3, 0.28f), Bars = new Vector4(2, 3, 0.05f, 0.07f), Life = new Vector4(0.55f, 0.55f, 0.07f, 0), Shut = new Vector4(0, 0, 0, 0.24f), Tops = new[] { EuroTop.Tiles, EuroTop.Mansard, EuroTop.GableOut }, Balconies = 0.45f, Flowers = 0.25f },
            ["prague villa"] = new EuroLook { Walls = new[] { "#F0E2B8", "#E3D0B0", "#DCE2D2", "#F2ECDE", "#E8CDB4", "#D8D2C0", "#EADBA4", "#E6DCCB" }, Trim = "#F8F4E8", Frame = "#5E3E2A", Foot = "#A09480", Floor = 3.2f, RoofHex = "#9E4C34", Shops = 20, Iron = "#1C1E22",
                Cell = new Vector4(2.7f, 3.2f, 1, 4.2f), Win = new Vector4(0.8f, 0.6f, 2.4f, 0.2f), Bars = new Vector4(2, 2, 0.05f, 0.05f), Life = new Vector4(0.6f, 0.6f, 0.1f, 0), Shut = new Vector4(0, 0, 0, 0.12f), Tops = new[] { EuroTop.Tiles, EuroTop.GableOut, EuroTop.Tiles }, Balconies = 0.15f, Flowers = 0.6f },
            // Salzburg: tall narrow pastel fronts with flat tops under the rock, stone frames round small windows; pale turn-of-the-century blocks across the river.
            ["salzburg old"] = new EuroLook { Walls = new[] { "#EFE4CC", "#CFDCCB", "#E8B93A", "#E3C3AE", "#D3DCE0", "#F2ECDC", "#E6D09A", "#D9BFA0" }, Trim = "#D9D0BE", Frame = "#FBF8F0", Foot = "#A79C8C", Noble = true, Floor = 3.5f, RoofSet = "shingle", RoofHex = "#6B6660", Shops = 19, Iron = "#1C1E22",
                Cell = new Vector4(2.5f, 3.5f, 1, 4.6f), Win = new Vector4(0.8f, 0.6f, 2.5f, 0.24f), Bars = new Vector4(2, 3, 0.05f, 0.06f), Life = new Vector4(0.6f, 0.6f, 0.08f, 0), Shut = new Vector4(0, 0, 0, 0.2f), Tops = new[] { EuroTop.Low, EuroTop.Low, EuroTop.Terrace }, Balconies = 0, Flowers = 0.45f },
            ["salzburg grand"] = new EuroLook { Walls = new[] { "#EDE3CC", "#E3D2A4", "#D8DDD2", "#E8D3BC", "#F1EBDC", "#D9CDB4", "#E6CFA0", "#CFD6D8" }, Trim = "#F4EFE2", Frame = "#F6F2E8", Foot = "#9C9486", Rustic = true, Noble = true, Floor = 3.9f, RoofSet = "shingle", RoofHex = "#635F5C", Shops = 19, Iron = "#1C1E22",
                Cell = new Vector4(2.8f, 3.9f, 1, 4.9f), Win = new Vector4(0.86f, 0.64f, 2.9f, 0.26f), Bars = new Vector4(2, 3, 0.05f, 0.06f), Life = new Vector4(0.6f, 0.58f, 0.08f, 0), Shut = new Vector4(0, 0, 0, 0.18f), Tops = new[] { EuroTop.Mansard, EuroTop.Tiles, EuroTop.Low }, Balconies = 0.3f, Flowers = 0.4f },
            ["salzburg villa"] = new EuroLook { Walls = new[] { "#F2E8CC", "#E6C98A", "#D9E0D0", "#F4F0E4", "#EAD3B4", "#D8DEE0", "#F0DCB0", "#E8E0CC" }, Trim = "#FAF6EA", Frame = "#F6F1E4", Foot = "#A39A8A", Floor = 3.2f, RoofSet = "shingle", RoofHex = "#6E5A4C", Shops = 19, Iron = "#5E3E2B", Shutters = new[] { "#3E6A46", "#5E4632", "#7A3A2A", "#4A5E6A" },
                Cell = new Vector4(2.6f, 3.2f, 1, 4), Win = new Vector4(0.8f, 0.62f, 2.4f, 0.2f), Bars = new Vector4(2, 3, 0.05f, 0.05f), Life = new Vector4(0.7f, 0.6f, 0.08f, 0), Shut = new Vector4(0.48f, 0.42f, 0.05f, 0.14f), Tops = new[] { EuroTop.GableOut, EuroTop.Gable, EuroTop.Tiles }, Balconies = 0.4f, Flowers = 0.7f },
            ["munich grand"] = new EuroLook { Walls = new[] { "#E3C98E", "#D9BE84", "#EAD9B0", "#C9B48A", "#E8D2A2", "#D6C49C", "#F0E4C6", "#C4AE86" }, Trim = "#F2E8D2", Frame = "#FFFFFF", Foot = "#9A8E78", Rustic = true, Noble = true, Floor = 4, RoofHex = "#9A4A32", Shops = 17, Iron = "#1C1E22",
                Cell = new Vector4(2.9f, 4, 1, 5), Win = new Vector4(0.8f, 0.62f, 3, 0.26f), Bars = new Vector4(2, 3, 0.05f, 0.06f), Life = new Vector4(0.55f, 0.5f, 0.08f, 0), Shut = new Vector4(0, 0, 0, 0.18f), Tops = new[] { EuroTop.Tiles, EuroTop.Mansard, EuroTop.Low }, Balconies = 0.3f, Flowers = 0.3f },
            // The palaces and museums of the north.
            ["palace"] = new EuroLook { Set = "ashlar", Walls = new[] { "#D5C4A4", "#E2CDA0", "#E3C77E", "#CDB690", "#C9A98A", "#DCD2BC", "#D8B27C", "#C9BC9F" }, Trim = "#E9E1D0", Frame = "#F1ECE0", Glass = "#BFD0D8", Foot = "#A59C8D", Rustic = true, Noble = true, Floor = 4.3f, RoofSet = "copper", RoofHex = "#6E9C8A", Shops = 7,
                Cell = new Vector4(3.3f, 4.3f, 2, 7), Win = new Vector4(0.85f, 0.7f, 3.3f, 0.3f), Bars = new Vector4(2, 4, 0.06f, 0.18f), Shut = new Vector4(0, 0, 0, 0.22f), Tops = new[] { EuroTop.Low }, Balconies = 0.04f, Flowers = 0 },
        };

        static Shader palazzo; static bool palazzoLooked;

        static EuroLook EuroLookOf(string name)
        {
            var s = euroLooks[name];
            if (s.Wall != null) return s;
            s.Stone = Surf.Get("concrete", s.Trim); s.Roof = EuroRoofing(s.RoofSet, s.RoofHex);
            var flat = s.Paint(0);
            if (!palazzoLooked) { palazzoLooked = true; palazzo = Resources.Load<Shader>("PocketPet/Palazzo"); }
            if (palazzo == null || flat == null || !flat.HasProperty("_BumpMap")) return SetWall(s, flat);
            var m = new Material(palazzo) { name = "Palazzo " + name };
            m.SetTexture("_BaseMap", flat.GetTexture("_BaseMap")); m.SetTextureScale("_BaseMap", flat.GetTextureScale("_BaseMap"));
            m.SetTexture("_BumpMap", flat.GetTexture("_BumpMap")); m.SetTexture("_MetallicGlossMap", flat.GetTexture("_MetallicGlossMap"));
            for (int i = 0; i < 8; i++) m.SetColor("_Wall" + i, s.Paint(i).GetColor("_BaseColor"));
            for (int i = 0; i < 4; i++) m.SetColor("_Shutter" + i, Shapes.Hex(s.Shutters[i % s.Shutters.Length]));
            m.SetColor("_Trim", Shapes.Hex(s.Trim)); m.SetColor("_Frame", Shapes.Hex(s.Frame)); m.SetColor("_Glass", Shapes.Hex(s.Glass)); m.SetColor("_Foot", Shapes.Hex(s.Foot));
            m.SetVector("_Cell", s.Cell); m.SetVector("_Win", s.Win); m.SetVector("_Bars", s.Bars); m.SetVector("_Life", s.Life); m.SetVector("_Shut", s.Shut);
            return SetWall(s, m);
        }
        static EuroLook SetWall(EuroLook s, Material m) { s.Wall = m; return s; }

        static Material EuroRoofing(string set, string hex) => set == "copper" ? Surf.Get("brushed", hex, 0.5f) : Surf.Get(set, hex);

        /// One building of a block. R is measured from the middle of its block.
        class EuroLot
        {
            public Rect R; public float Y, Deep; public int Floors, Id, Seed, Streets, Joined; public EuroLook L; public EuroTop Top; public Material Roof; public bool Aloft /* stands on something, no doors */, Closed;     // Closed: no shops in it
            public string Sign, SignInk, SignBoard; public int SignSide = -1; public float SignAt; public bool Home;     // somebody's own front door
            public readonly float[] Next = new float[4];                                         // how high the neighbor stands on each side
            public readonly float[] From = new float[4], To = new float[4];                      // and the stretch of the side it covers
            public float Tall => EuroFoot + (Floors - 1) * L.Floor;
            public bool On(int side) => (Streets & (1 << side)) != 0;
        }
        const float EuroFoot = 4.6f;      // the street floor, shops and all

        /// A house of its own, described once and built twice (see Plot in TownHouses.cs).
        class EuroHouse { public Vector3 At; public Quaternion Turn; public HousePaint C; public int Seed; public System.Action<Plot> Make; }

        /// One side of a block: what's only there when you're close.
        class EuroFace
        {
            public Bounds Area; public int Side;
            public readonly List<EuroLot> Lots = new List<EuroLot>();
            public readonly List<(int unit, Vector3 at, Quaternion turn)> Shops = new List<(int, Vector3, Quaternion)>();
            public GameObject Far, Near; public Kit K;      // Side 9: the houses and things of the block, measured in the world
            public int Made; public bool Ready, Seen;
            public readonly List<GameObject> Insides = new List<GameObject>(); public readonly List<Light> Lamps = new List<Light>(); public readonly List<Mesh> Own = new List<Mesh>();
            public readonly List<Renderer> Glows = new List<Renderer>(), Shades = new List<Renderer>();
        }

        class EuroBlock
        {
            public Vector3 At; public Bounds Area; public Rect Land;      // Land: the ring of streets, from the middle of the block
            public readonly List<EuroLot> Lots = new List<EuroLot>();
            public readonly List<EuroHouse> Houses = new List<EuroHouse>();
            public readonly List<System.Action<Kit>> Body = new List<System.Action<Kit>>(), Props = new List<System.Action<Kit>>();
            public readonly List<System.Action<Kit>> Far = new List<System.Action<Kit>>();                // only until its near shape is there
            public readonly List<EuroTreeSpot> Trees = new List<EuroTreeSpot>();
            public readonly List<(Vector3 at, int kind, float yaw)> Posts = new List<(Vector3, int, float)>();
            public readonly List<EuroFace> Faces = new List<EuroFace>();
            public GameObject Go, Skyline; public Kit K, Glow; public Kit[] Shades;      // Skyline: what stands here while the block itself doesn't (TownEuroFar.cs)
            public int Made; public bool Ready;
            public readonly List<Mesh> Own = new List<Mesh>(); public readonly List<Renderer> Glows = new List<Renderer>();
        }

        static readonly Dictionary<Abroad.Land, List<EuroBlock>> euroLands = new Dictionary<Abroad.Land, List<EuroBlock>>();
        /// Every building of a country abroad, by the ground it stands on.
        public static IEnumerable<Rect> EuroBuildings { get { foreach (var r in euroByWall.Keys) yield return r; foreach (var r in euroCots.Keys) yield return r; } }
        /// Every block building abroad with how high its roof stands (for lines of sight, e.g. the sniper's).
        /// The roofs you can lie down on: terraces, and the low roofs behind a balustrade. Not the pitched tiles and gables.
        public static IEnumerable<(Rect foot, float top)> EuroFlatRoofs { get { foreach (var kv in euroByWall) { var t = kv.Value.l.Top; if (t == EuroTop.Terrace || t == EuroTop.Mansard || t == EuroTop.Low) yield return (kv.Key, kv.Value.l.Y + kv.Value.l.Tall + 0.06f); } } }
        public static IEnumerable<(Rect foot, float top)> EuroRoofs { get { foreach (var kv in euroByWall) yield return (kv.Key, kv.Value.l.Y + kv.Value.l.Tall); } }
        static readonly Dictionary<Rect, (EuroBlock b, EuroLot l)> euroByWall = new Dictionary<Rect, (EuroBlock, EuroLot)>();
        static readonly Dictionary<(Abroad.Land, Vector2Int), EuroBlock> euroLoose = new Dictionary<(Abroad.Land, Vector2Int), EuroBlock>();
        static EuroBlock euroOpen; static Abroad.Land euroLand;

        // ---------- Filing what stands where (called while a country is built) ----------

        /// Starts a block. `land` (measured from the country's middle) is what its buildings fill: sides of
        /// a building on its edge look at a street.
        public static void EuroBegin(Abroad.Land l, Rect land, float y = 0)
        {
            euroLand = l;
            var at = l.W(land.center.x, y, land.center.y);
            euroOpen = new EuroBlock { At = at, Land = new Rect(-land.width / 2, -land.height / 2, land.width, land.height) };
            Grow(euroOpen, at, true); EuroBlocks(l).Add(euroOpen);
        }
        static List<EuroBlock> EuroBlocks(Abroad.Land l) { l = l.Base ?? l; if (!euroLands.TryGetValue(l, out var list)) euroLands[l] = list = new List<EuroBlock>(); return list; }
        static void Grow(EuroBlock b, Vector3 p, bool first = false) { if (first) b.Area = new Bounds(p, Vector3.zero); else b.Area.Encapsulate(p); }

        /// The block for things that stand on their own: one for every 80 m of countryside.
        static EuroBlock Loose(Abroad.Land l, Vector3 at)
        {
            l = l.Base ?? l; var key = (l, new Vector2Int(Mathf.FloorToInt(at.x / 80), Mathf.FloorToInt(at.z / 80)));
            if (euroLoose.TryGetValue(key, out var b)) return b;
            b = new EuroBlock { At = new Vector3((key.Item2.x + 0.5f) * 80, 0, (key.Item2.y + 0.5f) * 80), Land = new Rect(0, 0, 0, 0) };
            Grow(b, at, true); EuroBlocks(l).Add(b); euroLoose[key] = b;
            return b;
        }

        /// Puts a building in the open block. r is measured from the country's middle.
        public static void EuroBuilding(Rect r, string look, int floors, int seed, int paint = -1, int top = -1, string roof = null)
        {
            foreach (var part in EuroLeft(euroLand, r)) EuroAdd(euroOpen, euroLand, part, euroOpen.At.y, look, floors, seed, 0, paint, top, roof);
        }

        /// What is left of a building where a row of houses opens for the ramp of a garage, or for a way through to its yard.
        static List<Rect> EuroLeft(Abroad.Land l, Rect r)
        {
            var world = l.R(r.xMin, r.yMin, r.xMax, r.yMax); var left = new List<Rect> { world };
            void Open(Rect gap, bool alongX)
            {
                for (int i = left.Count - 1; i >= 0; i--)
                {
                    var o = left[i]; if (!o.Overlaps(gap)) continue; left.RemoveAt(i); const float least = 4;
                    if (alongX) { if (gap.xMin - o.xMin > least) left.Add(Rect.MinMaxRect(o.xMin, o.yMin, gap.xMin, o.yMax)); if (o.xMax - gap.xMax > least) left.Add(Rect.MinMaxRect(gap.xMax, o.yMin, o.xMax, o.yMax)); }
                    else { if (gap.yMin - o.yMin > least) left.Add(Rect.MinMaxRect(o.xMin, o.yMin, o.xMax, gap.yMin)); if (o.yMax - gap.yMax > least) left.Add(Rect.MinMaxRect(o.xMin, gap.yMax, o.xMax, o.yMax)); }
                }
            }
            // A car dealership takes its piece out of the houses on its street; the ones round the corner end where it begins (CityDealer.cs).
            if (SellPlot is (Rect plot, Rect _, float look) && world.Overlaps(plot)) { bool northSouth = Mathf.Abs(Mathf.DeltaAngle(look, 0)) % 180 < 1, row = look < 90 ? Mathf.Abs(world.yMin - plot.yMin) < 0.3f : look < 200 && Mathf.Abs(world.yMax - plot.yMax) < 0.3f; Open(plot, northSouth ? row : !row); }
            foreach (var b in Basement.All) if (b.Far) Open(b.OnMap(Rect.MinMaxRect(b.RampX - b.Wall - 0.7f, b.RampA - 1, b.RampX + b.Wall + 0.7f, b.Roof + 1.5f)), Mathf.Abs(Mathf.DeltaAngle(b.Yaw, 0)) % 180 < 1);
            // The home on Gamla Öya has its door on the yard: this is the way out to the lane.
            Open(Rect.MinMaxRect(157.5f, -21108, 162.5f, -21097), true);
            for (int i = 0; i < left.Count; i++) left[i] = new Rect(left[i].x - l.Origin.x, left[i].y - l.Origin.y, left[i].width, left[i].height);
            return left;
        }

        /// A building on its own, windows and doors all round (streets: the sides with a front, 1 S 2 N 4 W 8 E).
        public static void EuroAlone(Abroad.Land l, Rect r, float y, string look, int floors, int seed, int streets = 15, int paint = -1, int top = -1, string roof = null, float deep = 0.6f, bool shops = true)
            => EuroAdd(Loose(l, l.W(r.center.x, 0, r.center.y)), l, r, y, look, floors, seed, streets, paint, top, roof, deep, shops);

        static void EuroAdd(EuroBlock b, Abroad.Land l, Rect r, float y, string look, int floors, int seed, int streets, int paint, int top, string roof, float deep = 0.6f, bool shops = true)
        {
            var world = l.R(r.xMin, r.yMin, r.xMax, r.yMax);
            var s = euroLooks[look]; int h = Mathf.Abs(seed * 7919 + 13);
            var lot = new EuroLot
            {
                R = new Rect(world.x - b.At.x, world.y - b.At.z, r.width, r.height), Y = y - b.At.y, L = s, Floors = Mathf.Max(1, floors), Seed = h, Deep = deep, Closed = !shops, Aloft = euroOver,
                Id = paint >= 0 ? paint : h % 32, Streets = streets, Top = top >= 0 ? (EuroTop)top : s.Tops[h / 7 % s.Tops.Length],
            };
            if (roof != null) lot.Roof = EuroRoofing(roof.Split('|')[0], roof.Split('|')[1]);
            lot.L.Name = look;
            if (b.Land.width > 0)
            {
                const float e = 0.3f; var a = b.Land;
                if (Mathf.Abs(lot.R.yMin - a.yMin) < e) lot.Streets |= 1; if (Mathf.Abs(lot.R.yMax - a.yMax) < e) lot.Streets |= 2;
                if (Mathf.Abs(lot.R.xMin - a.xMin) < e) lot.Streets |= 4; if (Mathf.Abs(lot.R.xMax - a.xMax) < e) lot.Streets |= 8;
            }
            foreach (var o in b.Lots)
            {
                Meet(lot, o); Meet(o, lot);
            }
            b.Lots.Add(lot);
            var lo = new Vector3(world.xMin, y, world.yMin); Grow(b, lo); Grow(b, lo + new Vector3(r.width, lot.Tall + 5, r.height));
            if (euroOver) { l.Solid(world, y, 1e6f); return; }
            l.Solid(world); euroByWall[world] = (b, lot);
        }

        /// Does o stand against a side of a?
        static void Meet(EuroLot a, EuroLot o)
        {
            for (int i = 0; i < 4; i++)
            {
                float gap = i == 0 ? a.R.yMin - o.R.yMax : i == 1 ? o.R.yMin - a.R.yMax : i == 2 ? a.R.xMin - o.R.xMax : o.R.xMin - a.R.xMax;
                if (Mathf.Abs(gap) > 0.05f) continue;
                float lap = i < 2 ? Mathf.Min(a.R.xMax, o.R.xMax) - Mathf.Max(a.R.xMin, o.R.xMin) : Mathf.Min(a.R.yMax, o.R.yMax) - Mathf.Max(a.R.yMin, o.R.yMin);
                if (lap < 0.7f * (i < 2 ? a.R.width : a.R.height)) continue;
                a.Joined |= 1 << i; a.Next[i] = Mathf.Max(a.Next[i], o.Y + o.Tall - a.Y);
                a.From[i] = Mathf.Max(0, i == 0 ? o.R.xMin - a.R.xMin : i == 1 ? a.R.xMax - o.R.xMax : i == 2 ? a.R.yMax - o.R.yMax : o.R.yMin - a.R.yMin); a.To[i] = a.From[i] + lap;
            }
        }

        /// The plot of the dealership in the block that's being filled, the same with its piece of sidewalk, and which way it looks.
        public static (Rect plot, Rect clear, float yaw)? SellPlot;
        public static bool OnLot(float x, float z, float pad) { if (SellPlot == null) return false; var r = SellPlot.Value.clear; return x > r.xMin - pad && x < r.xMax + pad && z > r.yMin - pad && z < r.yMax + pad; }

        /// Floors on top of a hall: a building in the city's own look that starts at height y, with nothing under it to bump into.
        public static void EuroOver(Abroad.Land l, Rect r, float y, string look, int floors, int seed) { euroOver = true; try { EuroAdd(Loose(l, l.W(r.center.x, 0, r.center.y)), l, r, y, look, floors, seed, 15, -1, -1, null, 0.6f, false); } finally { euroOver = false; } }
        static bool euroOver;

        /// A cottage or villa made of house parts: at is the middle of its front wall (world), yaw 0 looks south.
        static void EuroHome(Abroad.Land l, Vector3 at, float yaw, HousePaint paint, int seed, float reach, float high, System.Action<Plot> make)
        {
            var b = Loose(l, at);
            b.Houses.Add(new EuroHouse { At = at - b.At, Turn = Quaternion.Euler(0, yaw, 0), C = paint, Seed = seed, Make = make });
            Grow(b, at - new Vector3(reach, 0, reach)); Grow(b, at + new Vector3(reach, high, reach));
        }

        /// Anything else that belongs to a place: body shows from afar, near only close up. Both are
        /// handed the point to build at.
        public static void EuroThing(Abroad.Land l, Vector3 at, float reach, float high, System.Action<Kit, Vector3> body, System.Action<Kit, Vector3> near = null)
        {
            var b = Loose(l, at); var from = at - b.At;
            if (body != null) b.Body.Add(k => body(k, from));
            if (near != null) b.Props.Add(k => near(k, at));
            Grow(b, at - new Vector3(reach, 0, reach)); Grow(b, at + new Vector3(reach, high, reach));
        }

        /// Is the wall `r` one of ours? Then its front door goes where the shopfront or gate can stand, and
        /// the front is built round it. Gives back how far along the wall (world x or z) the door is.
        public static bool EuroDoor(Rect r, int side, float along, string sign, string ink, string board, bool home, out float at)
        {
            at = along;
            // Abroad counts its sides west, east, south, north.
            int i = side == 0 ? 2 : side == 1 ? 3 : side == 2 ? 0 : 1;
            if (euroCots.TryGetValue(r, out var cot))
            {
                if (cot.Front != i || cot.Sign != null) return false;
                cot.Sign = sign; cot.Ink = ink; cot.Board = board; at = cot.Along;
                return true;
            }
            if (!euroByWall.TryGetValue(r, out var hit)) return false;
            var l = hit.l;
            if (!l.On(i) || l.Sign != null) return false;
            float lo = i < 2 ? r.xMin : r.yMin, wide = i < 2 ? r.width : r.height, half = home ? 1.7f : wide >= ShopWide + 0.2f ? ShopWide / 2 + 0.1f : 1.7f;
            at = Mathf.Clamp(along, lo + half, lo + wide - half);
            // Along the wall as you see it from outside: north and west fronts run the other way.
            l.SignAt = i == 0 || i == 3 ? at - lo : wide - (at - lo);
            l.Sign = sign; l.SignInk = ink; l.SignBoard = board; l.SignSide = i; l.Home = home || wide < ShopWide + 0.2f;
            return true;
        }

        public static void EuroClear(Abroad.Land l)
        {
            WoodClear(l);
            if (!euroLands.TryGetValue(l, out var list)) return;
            foreach (var b in list) { SkylineDown(b); EuroDown(b); }
            euroLands.Remove(l); euroOpen = null;
            var gone = new List<(Abroad.Land, Vector2Int)>(); foreach (var k in euroLoose.Keys) if (k.Item1 == l) gone.Add(k); foreach (var k in gone) euroLoose.Remove(k);
            // Only this country's: another one may be up already.
            var walls = new List<Rect>(); foreach (var r in euroByWall.Keys) if (l.Area.Overlaps(r)) walls.Add(r); foreach (var r in walls) euroByWall.Remove(r);
            walls.Clear(); foreach (var r in euroCots.Keys) if (l.Area.Overlaps(r)) walls.Add(r); foreach (var r in walls) euroCots.Remove(r);
            if (euroRootOf == l) { euroRoot = null; euroRootOf = null; }
            // Its shops go with it.
            if (euroTown == null) return;
            var ids = new List<int>(); foreach (var id in euroTown.unitMade.Keys) if (id >= 600 && id < 800 || id >= 900) ids.Add(id);     // 800 to 899 are the West's
            foreach (var id in ids)
            {
                var go = euroTown.unitMade[id]; if (go == null) continue;
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null && mf.sharedMesh.name == Kit.KitMesh) Object.Destroy(mf.sharedMesh);
                Object.Destroy(go); euroTown.unitMade.Remove(id);
            }
        }

        // ---------- Putting blocks up and taking them down ----------

        static Town euroTown;
        static Transform euroRoot;
        static Abroad.Land euroRootOf;
        static readonly System.Diagnostics.Stopwatch euroClock = new System.Diagnostics.Stopwatch();
        static float euroNight = -1;
        const float EuroUp = 440, EuroGone = 540, FaceUp = 105, FaceShow = 78, FaceGone = 165;
        /// For the test tours: blocks up, sides up, hidden behind others, the longest a frame spent building.
        public static int EuroBlocksUp, EuroFacesUp; public static int EuroHidden => euroSight.Hidden; public static float EuroWorst;
        /// Test tours only: Rush puts everything in reach up without minding the frame rate; Busy is true while there's more to do.
        public static bool EuroRush, EuroBusy;
        /// You're not there yet: put up what's round `me`, whatever the camera is looking at.
        public static bool EuroAhead;

        static float Off(Bounds b, Vector3 p) => Mathf.Sqrt(b.SqrDistance(p));

        /// Every frame while you're abroad. `now` puts up what's round you at once (you just got there).
        public static void EuroTick(Abroad.Land l, Vector3 me, bool now)
        {
            if (l != null) WoodTick(l, me, now);
            if (l == null || !euroLands.TryGetValue(l, out var list)) return;
            if (euroTown == null) { euroTown = Object.FindFirstObjectByType<Town>(); if (euroTown == null) return; EuroUnits(); }
            if (euroRootOf != l || euroRoot == null)
            {
                // Off the train in another country: the streets you left come down, these go under their own country.
                foreach (var other in euroLands) foreach (var b in other.Value) { SkylineDown(b); if (b.Go != null || b.K != null || b.Ready) EuroDown(b); }
                if (euroRoot != null) Object.Destroy(euroRoot.gameObject);
                euroRoot = new GameObject("Streets of " + l.Name).transform; euroRoot.SetParent(l.Root, false); euroRootOf = l; Shader.SetGlobalVector("_CityShadeAt", Vector4.zero);
            }
            var cam = Camera.main; var eye = cam != null && !now && !EuroAhead ? cam.transform.position : me + Vector3.up * 3;
            var at = now ? me : eye.y > 120 ? eye : Vector3.Lerp(me, eye, 0.5f);
            euroClock.Restart();
            // Which is next? The closest thing that isn't up yet; the sides of a block come after its body.
            float budget = now || EuroRush ? 900 : 4; EuroBusy = false;
            for (int guard = 0; guard < 4000; guard++)
            {
                EuroBlock next = null; EuroFace nf = null; float best = 1e9f;
                foreach (var b in list)
                {
                    float d = Off(b.Area, at);
                    if (d > EuroGone) { if (b.Go != null || b.K != null) EuroDown(b); continue; }
                    if (!b.Ready) { if (d < (now ? 260 : EuroUp) && d * 0.6f < best) { best = d * 0.6f; next = b; nf = null; } continue; }
                    if (d > FaceGone) { foreach (var f in b.Faces) if (f.Near != null || f.K != null) FaceDown(f); continue; }
                    foreach (var f in b.Faces)
                    {
                        float fd = Off(f.Area, at);
                        if (!f.Ready && fd < (now ? 60 : FaceUp) && fd < best) { best = fd; next = b; nf = f; }
                    }
                }
                if (next == null) break;
                EuroBusy = true;
                if (nf != null) FaceStep(next, nf, l); else BlockStep(next);
                if (euroClock.Elapsed.TotalMilliseconds > (best < 30 && budget < 7 ? 7 : budget)) break;
            }
            EuroWorst = Mathf.Max(EuroWorst, now ? 0 : (float)euroClock.Elapsed.TotalMilliseconds);
            float night = Shader.GetGlobalFloat("_CityNight"); bool dark = night > 0.3f;
            EuroBlocksUp = EuroFacesUp = 0;
            foreach (var b in list)
            {
                if (!b.Ready) continue;
                EuroBlocksUp++;
                foreach (var g in b.Glows) if (g.enabled != dark) g.enabled = dark;
                foreach (var f in b.Faces)
                {
                    if (!f.Ready) continue;
                    EuroFacesUp++;
                    bool show = Off(f.Area, eye) < FaceShow;
                    if (f.Near.activeSelf != show) { f.Near.SetActive(show); if (f.Far != null) f.Far.SetActive(!show); }
                    if (Off(f.Area, at) > FaceGone) { FaceDown(f); continue; }
                    if (!show) continue;
                    foreach (var g in f.Glows) if (g.enabled != dark) g.enabled = dark;
                    foreach (var i in f.Insides) { bool on = (i.transform.position - eye).sqrMagnitude < 40 * 40; if (i.activeSelf != on) i.SetActive(on); }
                    foreach (var r in f.Shades) { bool on = (r.transform.position - eye).sqrMagnitude < 36 * 36; if (r.enabled != on) r.enabled = on; }
                    foreach (var p in f.Lamps) { bool on = (p.transform.position - eye).sqrMagnitude < 24 * 24; if (p.enabled != on) p.enabled = on; }
                }
            }
            euroNight = night;
            SkylineTick(list, eye, now);
            euroSight.Look(eye, now);
        }

        static void Made(GameObject go, List<Mesh> own) { foreach (var m in go.GetComponentsInChildren<MeshFilter>(true)) if (m.sharedMesh != null) own.Add(m.sharedMesh); Reach.Sort(go.transform); }

        /// The next piece of a block's body: a few buildings, then the meshes.
        static void BlockStep(EuroBlock b)
        {
            if (b.K == null)
            {
                b.K = new Kit { Chart = true }; b.Glow = new Kit(); b.Shades = new[] { new Kit { Chart = true }, new Kit { Chart = true }, new Kit { Chart = true }, new Kit { Chart = true }, new Kit { Chart = true } };
                b.Made = 0; b.Faces.Clear();
            }
            int i = b.Made++;
            if (i < b.Lots.Count) { EuroBody(b, b.Lots[i]); return; }
            i -= b.Lots.Count;
            if (i < b.Houses.Count) { var h = b.Houses[i]; h.Make(new Plot { K = b.K, Glow = b.Glow, O = h.At, R = h.Turn, M = h.Seed % 2 == 0 ? 1 : -1, C = h.C, Seed = h.Seed }); return; }
            i -= b.Houses.Count;
            if (i < b.Body.Count) { b.Body[i](b.K); return; }
            i -= b.Body.Count;
            if (i == 0)
            {
                foreach (var a in b.Far) a(b.Shades[4]);
                foreach (var t in b.Trees) { FarTree(t.Real ? b.Shades[4] : b.K, t.At - b.At, t); if (!t.Real && Trees.Material != null && t.High > 3 && Grown(t, out _, out _, out _)) b.K.Tube(Pt(t.Kind == EuroPlant.Birch ? "#D9D5CA" : "#5E4A3A", 0.1f), t.At - b.At, t.At - b.At + Vector3.up * t.High * 0.45f, 0.026f * t.High, 6, false, 0.014f * t.High); }
                foreach (var (at, kind, yaw) in b.Posts) LampPost(b.K, b.Glows, at, kind, yaw);
                return;
            }
            b.Go = new GameObject("Block"); b.Go.transform.SetParent(euroRoot, false); b.Go.transform.position = b.At;
            Made(b.K.Build(b.Go.transform, "Buildings", true, true), b.Own);
            var glow = b.Glow.Build(b.Go.transform, "Window light", false, true); Made(glow, b.Own);
            foreach (var r in glow.GetComponentsInChildren<Renderer>(true)) { r.receiveShadows = false; r.enabled = false; b.Glows.Add(r); }
            FarTrees(b.Go.transform, b, false);
            euroSight.Add(b, b.Go, null);
            foreach (var l in b.Lots) if (l.R.width > 5 && l.R.height > 5) euroSight.Wall(b, new Rect(l.R.x + b.At.x, l.R.y + b.At.z, l.R.width, l.R.height), b.At.y + l.Y + l.Tall);
            foreach (var f in b.Faces)
            {
                f.Far = b.Shades[f.Side].Build(b.Go.transform, "Shop windows from afar", false, true); Made(f.Far, b.Own);
            }
            if (b.Houses.Count + b.Props.Count + b.Trees.Count > 0)
            {
                var f = new EuroFace { Side = 9, Area = b.Area }; b.Faces.Add(f);
                f.Far = b.Shades[4].Build(b.Go.transform, "Trees and cars from afar", true, true); Made(f.Far, b.Own); FarTrees(f.Far.transform, b, true);
            }
            b.K = b.Glow = null; b.Shades = null; b.Ready = true;
        }

        static void EuroDown(EuroBlock b)
        {
            foreach (var f in b.Faces) FaceDown(f);
            foreach (var m in b.Own) Object.Destroy(m);
            if (b.Go != null) Object.Destroy(b.Go);
            b.Go = null; b.K = b.Glow = null; b.Shades = null; b.Own.Clear(); b.Glows.Clear(); b.Faces.Clear(); b.Ready = false; b.Made = 0;
            euroSight.Drop(b);
        }

        static void FaceDown(EuroFace f)
        {
            foreach (var m in f.Own) Object.Destroy(m);
            if (f.Near != null) Object.Destroy(f.Near);
            f.Near = null; f.K = null; f.Own.Clear(); f.Insides.Clear(); f.Lamps.Clear(); f.Glows.Clear(); f.Shades.Clear(); f.Ready = false; f.Made = 0;
            if (f.Far != null) f.Far.SetActive(true);
        }

        /// The next piece of one side of a block: a building's small parts, then the shops one by one.
        static void FaceStep(EuroBlock b, EuroFace f, Abroad.Land land)
        {
            if (f.K == null) { f.K = new Kit { Chart = true }; f.Made = 0; f.Near = new GameObject("Close up"); f.Near.transform.SetParent(b.Go.transform, false); if (f.Side == 9) f.Near.transform.position = Vector3.zero; f.Near.SetActive(false); }
            int i = f.Made++;
            if (f.Side == 9)
            {
                if (i < b.Houses.Count) { var h = b.Houses[i]; h.Make(new Plot { K = f.K, Holder = f.Near.transform, O = b.At + h.At, R = h.Turn, M = h.Seed % 2 == 0 ? 1 : -1, C = h.C, Seed = h.Seed, Near = true }); return; }
                i -= b.Houses.Count;
                if (i < b.Props.Count) { b.Props[i](f.K); return; }
                i -= b.Props.Count;
                if (i < b.Trees.Count) { if (b.Trees[i].Real) { NearTree(f.Near.transform, b.Trees[i]); NearTreeParts(f.K, b.Trees[i]); } return; }
            }
            else
            {
                if (i < f.Lots.Count) { FrontParts(b, f, f.Lots[i]); return; }
                i -= f.Lots.Count;
                if (i < f.Shops.Count)
                {
                    var (unit, at, turn) = f.Shops[i];
                    var go = Object.Instantiate(euroTown.Unit(unit), f.Near.transform);
                    go.transform.localPosition = at; go.transform.localRotation = turn;
                    var shade = go.transform.Find("Front/Shade"); if (shade != null) f.Shades.Add(shade.GetComponent<Renderer>());
                    var inside = go.transform.Find("Inside");
                    if (inside != null) { f.Insides.Add(inside.gameObject); f.Lamps.AddRange(inside.GetComponentsInChildren<Light>(true)); inside.gameObject.SetActive(false); }
                    return;
                }
            }
            var made = f.K.Build(f.Near.transform, "Parts", true, true);
            Made(made, f.Own); Reach.Sort(f.Near.transform); f.K = null; f.Ready = true;
            euroSight.Add(b, f.Near, f.Far);
        }

        // ---------- What roofs hide ----------

        static readonly EuroSight euroSight = new EuroSight();

        /// Horizon.cs for streets that come and go: blocks wholly below the line of the roofs in front
        /// of them aren't drawn.
        class EuroSight
        {
            const int Turns = 720; const float Near = 45, Slack = 4;
            class Item { public EuroBlock Of; public Bounds B; public Renderer[] R; public bool Hidden; }
            readonly List<Item> items = new List<Item>();
            readonly List<(EuroBlock of, Rect foot, float top)> walls = new List<(EuroBlock, Rect, float)>();
            readonly float[] rise = new float[Turns];
            readonly List<(float d, int i)> near = new List<(float, int)>(), order = new List<(float, int)>();
            Vector3 last = new Vector3(1e6f, 0, 0); bool fresh;
            public int Hidden;

            public void Clear() { items.Clear(); walls.Clear(); fresh = true; }
            public void Wall(EuroBlock b, Rect foot, float top) => walls.Add((b, foot, top));
            public void Add(EuroBlock b, GameObject a, GameObject _) { items.RemoveAll(i => i.R.Length > 0 && i.R[0] == null); items.Add(new Item { Of = b, B = b.Area, R = a.GetComponentsInChildren<MeshRenderer>(true) }); fresh = true; }
            public void Drop(EuroBlock b) { items.RemoveAll(i => i.Of == b); walls.RemoveAll(w => w.of == b); fresh = true; }

            static float Gap(float x0, float z0, float x1, float z1, Vector3 p) { float dx = PocketPet.Num.Max(x0 - p.x, p.x - x1, 0), dz = PocketPet.Num.Max(z0 - p.z, p.z - z1, 0); return Mathf.Sqrt(dx * dx + dz * dz); }
            static void Span(float x0, float z0, float x1, float z1, Vector3 p, out float mid, out float half)
            {
                mid = Mathf.Atan2((x0 + x1) / 2 - p.x, (z0 + z1) / 2 - p.z); half = 0;
                for (int i = 0; i < 4; i++)
                {
                    float a = Mathf.Atan2(((i & 1) == 0 ? x0 : x1) - p.x, ((i & 2) == 0 ? z0 : z1) - p.z) - mid;
                    if (a > Mathf.PI) a -= 2 * Mathf.PI; else if (a < -Mathf.PI) a += 2 * Mathf.PI;
                    half = Mathf.Max(half, Mathf.Abs(a));
                }
            }
            static readonly System.Comparison<(float d, int i)> Closest = (a, b) => a.d.CompareTo(b.d);

            public void Look(Vector3 eye, bool force)
            {
                if (!force && !fresh && (eye - last).sqrMagnitude < 1.4f) return;
                last = eye; fresh = false; near.Clear(); order.Clear(); Hidden = 0;
                for (int i = 0; i < Turns; i++) rise[i] = -10;
                for (int i = 0; i < walls.Count; i++)
                {
                    var (_, w, top) = walls[i];
                    float cx = Mathf.Max(Mathf.Abs(w.xMin - eye.x), Mathf.Abs(w.xMax - eye.x)), cz = Mathf.Max(Mathf.Abs(w.yMin - eye.z), Mathf.Abs(w.yMax - eye.z)), far = Mathf.Sqrt(cx * cx + cz * cz);
                    if (far > 300 || top < eye.y + 1 || Gap(w.xMin, w.yMin, w.xMax, w.yMax, eye) < 1) continue;
                    near.Add((far, i));
                }
                for (int i = 0; i < items.Count; i++) { var b = items[i].B; order.Add((Gap(b.min.x, b.min.z, b.max.x, b.max.z, eye), i)); }
                near.Sort(Closest); order.Sort(Closest);
                int next = 0;
                foreach (var (d, i) in order)
                {
                    while (next < near.Count && near[next].d <= d)
                    {
                        var (_, w, top) = walls[near[next].i]; float far = near[next++].d, up = (top - eye.y - 0.5f) / (far + Slack);
                        Span(w.xMin, w.yMin, w.xMax, w.yMax, eye, out float m, out float h); h -= Slack * 0.5f / Mathf.Max(Gap(w.xMin, w.yMin, w.xMax, w.yMax, eye), 2);
                        if (h <= 0) continue;
                        int a = Mathf.CeilToInt((m - h) / (2 * Mathf.PI) * Turns), z = Mathf.FloorToInt((m + h) / (2 * Mathf.PI) * Turns);
                        for (int t = a; t <= z; t++) { int q = (t % Turns + Turns) % Turns; if (rise[q] < up) rise[q] = up; }
                    }
                    var it = items[i]; bool hide = false;
                    if (d > Near && eye.y < 90)
                    {
                        float up = (it.B.max.y - eye.y + 1) / Mathf.Max(d - Slack, 1); hide = true;
                        Span(it.B.min.x, it.B.min.z, it.B.max.x, it.B.max.z, eye, out float m, out float h); h += Slack / d;
                        int a = Mathf.FloorToInt((m - h) / (2 * Mathf.PI) * Turns), z = Mathf.CeilToInt((m + h) / (2 * Mathf.PI) * Turns);
                        for (int t = a; t <= z; t++) if (rise[(t % Turns + Turns) % Turns] < up) { hide = false; break; }
                    }
                    if (hide) Hidden++;
                    if (hide == it.Hidden) continue;
                    it.Hidden = hide; foreach (var r in it.R) if (r != null) r.forceRenderingOff = hide;
                }
            }
        }
    }
}
