using System;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace HardGraft.Game.Money
{
    /// <summary>money/atm.ts and money/banking.ts: the two banks, their cash machines and branch counters.</summary>
    public static class Banking
    {
        static JToken D(string p) => MoneyData.At("bank/" + p);
        public static JToken Bank(string id) => D("banks/" + id);
        public static string BankName(string id) => (string)Bank(id)["name"];
        public static string bankOf(string label) => label == "lloyds" ? "lloyds" : "califax";
        public static string BranchOf(string id) => (string)D("branchOf/" + id);
        public static int ATM_MAX => (int)D("max");
        public static int NOTE => (int)D("note");
        public static int[] WITHDRAW_STEPS => MoneyData.Ints(D("withdrawSteps"));
        public static bool atmOpen() => GameSession.Has((string)D("flag"));

        public static int atmFee(string district, string machine = null, string mine = null)
        {
            if (machine != null && mine != null) return machine == mine ? 0 : (int)D("otherBankFee");
            return D("free").Any(x => (string)x == district) ? 0 : (int)D("payFee");
        }
        public static Result withdraw(double amount, string district, string machine = null)
        {
            var mine = Wallet.S.bank;
            if (mine == null) return Result.No("Card not recognised. Open an account first (CaliStore, on your phone).");
            int fee = atmFee(district, machine, mine);
            if (double.IsNaN(amount) || double.IsInfinity(amount) || Math.Floor(amount) <= 0) return Result.No("Please enter an amount.");
            int n = (int)Math.Floor(amount);
            if (n % NOTE != 0) return Result.No($"This machine can only dispense multiples of £{NOTE}.");
            if (n > ATM_MAX) return Result.No($"The maximum you can withdraw is £{ATM_MAX}.");
            if (GameSession.Bank < n + fee) return Result.No(fee > 0 ? $"Insufficient funds. This machine charges £{fee} per withdrawal." : "Insufficient funds.");
            GameSession.Bank -= n + fee;
            GameSession.Cash += n;
            Wallet.Record("cash", $"Cash withdrawal, {district}", -n);
            if (fee > 0) Wallet.Record("fees", machine != null && machine != mine ? $"{BankName(machine)} machine fee" : $"Cashpoint fee, {district}", -fee);
            GameSession.Notify();
            return new Result { ok = true, amount = n, fee = fee };
        }
        public static string accountNumber(string name, string id)
        {
            uint h = id == "califax" ? 7u : 13u;
            // for…of walks code points and takes each one's first unit.
            for (int i = 0; i < name.Length; i++)
            {
                h = unchecked(h * 31 + name[i]);
                if (char.IsHighSurrogate(name[i])) i++;
            }
            return $"{10 + h % 89:00}-{h % 100:00}-{h % 100000000:00000000}";
        }
        static string NotYours() => Wallet.S.bank != null ? $"You bank with {BankName(Wallet.S.bank)}." : "You haven’t got an account with us.";
        public static Result branchDeposit(double amount, string branch)
        {
            if (Wallet.S.bank != branch) return Result.No(NotYours());
            double n = Math.Min(Math.Floor(amount), GameSession.Cash);
            if (double.IsNaN(n) || n <= 0) return Result.No(GameSession.Cash <= 0 ? "You’ve no cash on you to pay in." : "How much?");
            GameSession.Cash -= (int)n;
            GameSession.Bank += (int)n;
            Wallet.Record("cash", $"Paid in at {BankName(branch)}, {BranchOf(branch)}", n);
            GameSession.Notify();
            return Result.Ok((int)n);
        }
        public static Result branchWithdraw(double amount, string branch)
        {
            if (Wallet.S.bank != branch) return Result.No(NotYours());
            double n = Math.Min(Math.Floor(amount), GameSession.Bank);
            if (double.IsNaN(n) || n <= 0) return Result.No(GameSession.Bank <= 0 ? "There’s nothing in your account." : "How much?");
            GameSession.Bank -= (int)n;
            GameSession.Cash += (int)n;
            Wallet.Record("cash", $"Withdrawn at {BankName(branch)}, {BranchOf(branch)}", -n);
            GameSession.Notify();
            return Result.Ok((int)n);
        }
        public static bool chooseBank(string id)
        {
            var was = Wallet.S.bank;
            if (was == id) return false;
            Wallet.S.bank = id;
            Wallet.Record("cash", was != null ? $"Account moved to {BankName(id)}" : $"Account opened with {BankName(id)}", 0);
            GameSession.Notify();
            return true;
        }
    }
}
