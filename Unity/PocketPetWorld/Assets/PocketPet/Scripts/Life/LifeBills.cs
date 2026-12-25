using System.Collections.Generic;
using UnityEngine;

namespace PocketPet
{
    /// Bills with teeth (optional): late fees, the power gets cut, the car gets repossessed and an
    /// eviction warning, while paying on time builds a credit score for cheaper loans and bigger homes.
    /// Turn bills off in the Bank app and none of this happens.
    public partial class Life
    {
        static readonly HashSet<string> Powered = new HashSet<string> { "tv", "computer", "stove", "shower", "fridge" };

        string CreditName => Save.credit >= 740 ? "Excellent" : Save.credit >= 670 ? "Good" : Save.credit >= 580 ? "Fair" : "Poor";
        float LoanRate => Save.credit >= 740 ? 1.04f : Save.credit >= 670 ? 1.08f : Save.credit >= 580 ? 1.12f : 1.2f;
        int Overdue => Save.billsDue > 0 && Save.billsSince >= 0 ? Save.day - Save.billsSince : 0;

        /// Extra block on a whole thing: the staff's things while you're only visiting, or the power being off at home.
        string PowerBlock(Thing t) => VisitorBlock(t) ?? PowerCut(t);
        string PowerCut(Thing t) => Save.powerOff && !Save.billsOff && t != null && Powered.Contains(t.Id) ? "The power's off. Pay your bills" : null;

        void BillsNewDay()
        {
            if (Save.billsOff) { Save.powerOff = false; Save.repo = false; return; }
            if (Save.billsDue <= 0) { Save.billsSince = -1; return; }
            if (Save.billsSince < 0) { Save.billsSince = Save.day; return; }
            int late = Overdue;
            if (late == 7)
            {
                int fee = Mathf.Max(25, Save.billsDue / 10);
                Save.billsDue += fee;
                Save.credit = Mathf.Max(300, Save.credit - 40);
                Notify("billlate" + Save.day, "Bank", "Your bills are a week late. A $" + fee + " late fee was added and your credit score dropped to " + Save.credit + ". The power gets cut in 3 days.", "Pay bills", () => PhoneDo("Pay bills online"), 6);
            }
            else if (late == 10 && !Save.powerOff)
            {
                Save.powerOff = true;
                Save.credit = Mathf.Max(300, Save.credit - 30);
                Notify("billpower" + Save.day, "Maple Power", "Your power has been shut off for nonpayment. No TV, computer, stove, fridge or hot shower until the bills are paid.", "Pay bills", () => PhoneDo("Pay bills online"), 6);
            }
            else if (late == 14 && !Save.repo && Save.carClaimed)
            {
                Save.repo = true;
                Save.credit = Mathf.Max(300, Save.credit - 60);
                Notify("billrepo" + Save.day, "Row Motors", "Your " + MyCar.Spec.Full + " has been repossessed: a boot is on the wheel and you can't drive it. Pay your bills to get it back.", "Pay bills", () => PhoneDo("Pay bills online"), 6);
            }
            else if (late == 21 || late == 28)
            {
                Save.credit = Mathf.Max(300, Save.credit - 50);
                Notify("billevict" + Save.day, "Landlord", "Final notice: pay the $" + Save.billsDue.ToString("N0") + " you owe or you'll be evicted. Your credit score is " + Save.credit + ".", "Pay bills", () => PhoneDo("Pay bills online"), 6);
            }
        }

        /// Paying clears everything and lifts the credit score (more for paying on time).
        void BillsPaid()
        {
            bool onTime = Overdue < 7;
            Save.credit = Mathf.Min(850, Save.credit + (onTime ? 12 : 4));
            bool was = Save.powerOff || Save.repo;
            Save.billsSince = -1; Save.powerOff = false; Save.repo = false;
            if (was) Toast("Power's back on and the boot is off your car. Credit score " + Save.credit + ".");
            else if (onTime) Toast("Paid on time. Credit score " + Save.credit + " (" + CreditName + ").");
        }

        void ToggleBills()
        {
            Save.billsOff = !Save.billsOff;
            if (Save.billsOff) { Save.billsDue = 0; Save.billsSince = -1; Save.powerOff = false; Save.repo = false; }
            Toast(Save.billsOff ? "Bills are off. Nothing to pay, nothing to lose." : "Bills are on. Pay on time to build your credit.");
            OpenBank();
        }
    }
}
