using System;
namespace Calc
{
    /// <summary>
    /// Dates хранит время как количество секунд от начала 2025 года.
    /// DateTime не используется.
    /// </summary>
    public class Dates : IComparable<Dates>
    {
        private readonly int _baseYear;
        private long _secondsFromYearStart;
        public int BaseYear => _baseYear;
        public long TotalSeconds => _secondsFromYearStart;
        public Dates() : this(1, 1, 0, 0, 0) { }
        public Dates(int month, int day, int hour, int minute, int second)
        {
            _baseYear = 2025;
            ValidateComponents(_baseYear, month, day, hour, minute, second);
            _secondsFromYearStart = ToSeconds(_baseYear, month, day, hour, minute, second);
        }
        private Dates(int baseYear, long secondsFromYearStart)
        {
            _baseYear = baseYear;
            if (secondsFromYearStart < 0) throw new ArgumentOutOfRangeException(nameof(secondsFromYearStart));
            _secondsFromYearStart = secondsFromYearStart;
        }
        public int CompareTo(Dates other)
        {
            if (other == null) return 1;
            return _secondsFromYearStart.CompareTo(other._secondsFromYearStart);
        }
        public static bool operator <(Dates a, Dates b) => a.CompareTo(b) < 0;
        public static bool operator >(Dates a, Dates b) => a.CompareTo(b) > 0;
        public static bool operator <=(Dates a, Dates b) => a.CompareTo(b) <= 0;
        public static bool operator >=(Dates a, Dates b) => a.CompareTo(b) >= 0;
        public static bool operator ==(Dates a, Dates b) => ReferenceEquals(a, b) || (a !=null && b !=null && a._secondsFromYearStart == b._secondsFromYearStart);
        public static bool operator !=(Dates a, Dates b) => !(a == b);
        public override bool Equals(object obj) => obj is Dates d && d._secondsFromYearStart == _secondsFromYearStart;
        public override int GetHashCode() => _secondsFromYearStart.GetHashCode();
        public static Dates operator +(Dates a, Dates b)
            => new Dates(a._baseYear, a._secondsFromYearStart + b._secondsFromYearStart);
        public static Dates operator -(Dates a, Dates b)
        {
            long res = a._secondsFromYearStart - b._secondsFromYearStart;
            if (res < 0) throw new InvalidOperationException("Результат меньше начала года.");
            return new Dates(a._baseYear, res);
        }
        public static Dates operator *(Dates a, double k)
        {
            if (k < 0) throw new ArgumentOutOfRangeException(nameof(k));
            long res = (long)Math.Round(a._secondsFromYearStart * k);
            return new Dates(a._baseYear, res);
        }
        public static Dates operator /(Dates a, double k)
        {
            if (k == 0) throw new DivideByZeroException();
            if (k < 0) throw new ArgumentOutOfRangeException(nameof(k));
            long res = (long)Math.Round(a._secondsFromYearStart / k);
            return new Dates(a._baseYear, res);
        }
        public Dates AddYears(int years) => AddMonths(years * 12);
        public Dates AddMonths(int months)
        {
            var (m, d, h, mi, s) = ToComponents();
            int targetMonth = m + months;
            int yearShift = 0;
            while (targetMonth > 12) { targetMonth -= 12; yearShift++; }
            while (targetMonth < 1) { targetMonth += 12; yearShift--; }
            int targetYear = _baseYear + yearShift;
            if (targetYear < _baseYear) throw new InvalidOperationException("Нельзя уйти раньше базового года.");
            int dim = DaysInMonth(targetYear, targetMonth);
            int newDay = Math.Min(d, dim);
            ValidateComponents(targetYear, targetMonth, newDay, h, mi, s);
            long secsInTargetYear = ToSeconds(targetYear, targetMonth, newDay, h, mi, s);
            long baseOffset = SecondsFromBaseYearStart(targetYear) + secsInTargetYear;
            return new Dates(_baseYear, baseOffset);
        }
        public Dates AddWeeks(int weeks) => AddDays(weeks * 7);
        public Dates AddDays(int days) => AddSeconds((long)days * 24 * 3600);
        public Dates AddHours(int hours) => AddSeconds((long)hours * 3600);
        public Dates AddMinutes(int minutes) => AddSeconds((long)minutes * 60);
        public Dates AddSeconds(long seconds)
        {
            long res = _secondsFromYearStart + seconds;
            if (res < 0) throw new InvalidOperationException("Результат меньше начала года.");
            return new Dates(_baseYear, res);
        }
        public string ToReadableString()
        {
            long remaining = _secondsFromYearStart;
            int year = _baseYear;
            int years = 0, months = 0;

            while (remaining >= SecondsInYear(year))
            {
                remaining -= SecondsInYear(year);
                year++; years++;
            }
            int month = 1;
            while (month <= 12)
            {
                long secMonth = (long)DaysInMonth(year, month) * 24 * 3600;
                if (remaining >= secMonth)
                {
                    remaining -= secMonth;
                    months++; month++;
                }
                else break;
            }
            int days = (int)(remaining / (24 * 3600));
            remaining %= (24 * 3600);
            int hours = (int)(remaining / 3600);
            remaining %= 3600;
            int minutes = (int)(remaining / 60);
            int seconds = (int)(remaining % 60);
            return $"{years} лет {months} месяцев {days} дней {hours} часов {minutes} минут {seconds} секунд";
        }

        private (int month, int day, int hour, int minute, int second) ToComponents()
        {
            long remaining = _secondsFromYearStart;
            int year = _baseYear;

            while (remaining >= SecondsInYear(year))
            {
                remaining -= SecondsInYear(year);
                year++;
            }

            int month = 1;
            while (month <= 12)
            {
                long secMonth = (long)DaysInMonth(year, month) * 24 * 3600;
                if (remaining >= secMonth)
                {
                    remaining -= secMonth;
                    month++;
                }
                else break;
            }

            int day = (int)(remaining / (24 * 3600)) + 1;
            remaining %= (24 * 3600);
            int hour = (int)(remaining / 3600);
            remaining %= 3600;
            int minute = (int)(remaining / 60);
            int second = (int)(remaining % 60);
            return (month, day, hour, minute, second);
        }

        private static void ValidateComponents(int year, int month, int day, int hour, int minute, int second)
        {
            if (month < 1 || month > 12) throw new ArgumentOutOfRangeException(nameof(month));
            if (hour < 0 || hour > 23) throw new ArgumentOutOfRangeException(nameof(hour));
            if (minute < 0 || minute > 59) throw new ArgumentOutOfRangeException(nameof(minute));
            if (second < 0 || second > 59) throw new ArgumentOutOfRangeException(nameof(second));
            int dim = DaysInMonth(year, month);
            if (day < 1 || day > dim) throw new ArgumentOutOfRangeException(nameof(day));
        }

        private static bool IsLeap(int year)
        {
            if (year % 400 == 0) return true;
            if (year % 100 == 0) return false;
            return year % 4 == 0;
        }

        private static int DaysInMonth(int year, int month)
        {
            switch (month)
            {
                case 1: return 31;
                case 2: return IsLeap(year) ? 29 : 28;
                case 3: return 31;
                case 4: return 30;
                case 5: return 31;
                case 6: return 30;
                case 7: return 31;
                case 8: return 31;
                case 9: return 30;
                case 10: return 31;
                case 11: return 30;
                case 12: return 31;
                default:
                    throw new ArgumentOutOfRangeException(nameof(month));
            }
        }

        private static long SecondsInYear(int year) => (long)(IsLeap(year) ? 366 : 365) * 24 * 3600;

        private static long ToSeconds(int year, int month, int day, int hour, int minute, int second)
        {
            long secs = 0;
            for (int m = 1; m < month; m++)
                secs += (long)DaysInMonth(year, m) * 24 * 3600;

            secs += (long)(day - 1) * 24 * 3600;
            secs += (long)hour * 3600 + (long)minute * 60 + second;
            return secs;
        }

        private long SecondsFromBaseYearStart(int actualYear)
        {
            long offset = 0;
            for (int y = _baseYear; y < actualYear; y++)
                offset += SecondsInYear(y);
            return offset;
        }
    }
}
