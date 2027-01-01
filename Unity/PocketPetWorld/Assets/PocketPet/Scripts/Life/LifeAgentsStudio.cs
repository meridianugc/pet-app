using System;
using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Summit Pictures with an agent: they rent out the stages and now and then make a picture of their own, paid from
    /// the profit set aside. What you shoot yourself comes first: they wait a week after every picture.
    public partial class Life
    {
        const int AgentFilmGap = 7;

        static partial void StudioSide(List<SideBiz> to) => to.Add(new SideBiz
        {
            Key = "summitpictures", Name = "Summit Pictures", What = "Movie studio", Land = "west", Icon = "clapper-board", Sector = "fun",
            Owned = l => l.Save.studio, Made = l => l.StudioMade(), Work = (l, a) => l.AgentFilm(a),
        });

        /// Yesterday at the studio: the stages, and the tickets that came in this morning.
        int StudioMade()
        {
            int t = StudioRent;
            foreach (var f in Save.films) { int age = Save.day - f.day; if (age >= 1 && age <= BoxOffice.Length) t += Mathf.RoundToInt(f.gross * BoxOffice[age - 1]); }
            return t;
        }

        void AgentFilm(BizAgent a)
        {
            if (a.style == 0 || InTheMaking != null || Save.films.Exists(f => Save.day - f.day < AgentFilmGap)) return;
            // The kind you've made least of, with the star who's best at it if the money reaches that far.
            int budget = -1, star = -1, genre = -1, most = 0;
            for (int s = 0; s < FilmStars.Length; s++)
                for (int b = 0; b < FilmBudgets.Length; b++)
                {
                    int cost = FilmStars[s].price + FilmBudgets[b].cost;
                    // A star dearer than the picture itself never pays off.
                    if (FilmStars[s].price > FilmBudgets[b].cost * 2 || cost > a.fund || !AgentCan(cost) || cost <= most) continue;
                    most = cost; budget = b; star = s; genre = FilmStars[s].best;
                }
            if (budget < 0) return;
            var film = new StudioFilm { title = TitleFor(genre), genre = genre, star = star, cost = most, day = Save.day + OpensAfter };
            Save.money -= most; a.fund -= most; a.calls++;
            FilmResult(film, 0.55f + a.eye * 0.03f); Save.films.Add(film);
            AgentLog(a, "summitpictures", "clapper-board", "Shot \"" + film.title + "\" with " + FilmStars[star].name + " for $" + most.ToString("N0"));
        }
    }
}
