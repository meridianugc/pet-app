using System;
using System.Collections.Generic;

namespace PocketPet
{
    /// One office lease in Halden Tower: who, which floor, and the deal you signed.
    [Serializable]
    public class OfficeLease
    {
        public int floor;
        public int co;            // index into Realty companies, -1 = your own front company
        public int rent;          // per day, before escalations already applied
        public int days;          // days left
        public int term;          // days signed for
        public int free;          // free days left
        public int esc;           // % rent goes up every 30 days
        public int sinceEsc;      // days since the last bump
        public int deposit;       // held deposit
        public int cash;          // % of rent paid in cash under the table (dirty)
        public bool net;          // they pay their own utilities
        public bool front;        // your shell company (launders)
        public bool bugged;       // you bugged their boardroom
        public int owed;          // late rent
        public int rel = 60;      // how happy they are with you, 0-100
    }

    /// One apartment in The Vantage.
    [Serializable]
    public class AptUnit
    {
        public int floor, slot;   // slot 0-3 = A-D
        public int kind;          // 0 vacant, 1 rented, 2 grow room, 3 stash, 4 short-stay, 5 card room, 6 safe house
        public int who;           // tenant name seed
        public int rent, days, owed;
        public int fix = -1;      // pending repair (index into Realty fixes), -1 none
        public int fixDays;
        public int mood = 70;
        public int shown = -1;    // day you showed it (fills next day)
        public int done = -1;     // day the black-hat use last paid out or was tended
    }

    [Serializable]
    public class RealtySave
    {
        public bool office, apts;
        public int officeLoan, aptsLoan, officePay, aptsPay, missed;
        public List<OfficeLease> leases = new List<OfficeLease>();
        public List<AptUnit> units = new List<AptUnit>();
        public int aptTier = 1, screening = 1;
        public int paidDay = -1, lastNet, total, lastOffice, lastApts, lastBiz, lastClean;
        public List<string> biz = new List<string>();
        public int bizTotal;
        // Building staff and side operations.
        public bool guard, concierge, mining, stalls, cages, broker;
        public int callers;
        public int staged;            // bit per office floor that's staged for tours
        public int tipCo = -1, tipDay = -1; public bool tipUp;
        public int camDay = -1, envelopeDay = -1, freightDay = -1, cookDay = -1, partyDay = -1, partyClean, confDay = -1, pitchDay = -1;
        public int cartelDay = -1, phonesDay = -1, packageDay = -1, heliDay = -1, tradeDay = -1, tradeCount, tapDay = -1, cookedDay = -1, coinDay = -1, trades, tradesDay = -1;
        public int walked;            // bit per company that walked away today
        public int walkedDay = -1;
        public int talks;             // bit per company you've already talked to today (patience)
        public int lastFloor = 1, lastTower = 0;
    }
}
