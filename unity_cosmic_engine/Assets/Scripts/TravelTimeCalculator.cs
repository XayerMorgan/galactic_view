using System;
using UnityEngine;

namespace CosmicZoom
{
    public enum UnitSystem
    {
        Kilometers = 0,
        Miles = 1,
        Dual = 2
    }

    /// <summary>
    /// Computes relativistic travel durations based on the universal constant c (299,792.458 km/s).
    /// Handles scales spanning from planetary orbits (Light-Hours) to the cosmological horizon (Giga-Light-Years).
    /// Supports metric (km), imperial (miles), and dual (both) measurement systems.
    /// </summary>
    public static class TravelTimeCalculator
    {
        // Unit Conversion Constants
        public const double KM_TO_MILES = 0.621371192237334;

        // Fundamental Astronomical & Physical Constants
        public const double C_KM_S = 299792.458; // Speed of light in km/s (186,282.4 mi/s)
        public const double AU_KM = 149597870.7; // 1 Astronomical Unit in km (92.96 million miles)
        public const double LY_KM = 9.4607304725808e12; // 1 Light-Year in km (5.879e12 miles)
        public const double LH_KM = C_KM_S * 3600.0; // 1 Light-Hour in km (~1.07925e9 km)
        public const double MLY_KM = LY_KM * 1e6; // 1 Mega-Light-Year in km
        public const double GLY_KM = LY_KM * 1e9; // 1 Giga-Light-Year in km

        // Benchmark stage diameters in kilometers
        public const double STAGE_1_SOLAR_KM = 60.14 * AU_KM; // Neptune orbital diameter (~8.996e9 km)
        public const double STAGE_2_GALAXY_KM = 100000.0 * LY_KM; // Milky Way disk (~9.461e17 km)
        public const double STAGE_3_LOCAL_KM = 10.0 * MLY_KM; // Local Group cluster (~9.461e19 km)
        public const double STAGE_4_UNIVERSE_KM = 93.0 * GLY_KM; // Observable Universe diameter (~8.798e23 km)

        // Vehicle velocity benchmarks in km/s
        public const double SPEED_PHOTON = C_KM_S; // 1.0c
        public const double SPEED_RELATIVISTIC = 0.1 * C_KM_S; // 0.1c (~29,979 km/s)
        public const double SPEED_PARKER_SOLAR_PROBE = 192.0; // Max recorded heliocentric speed (km/s)
        public const double SPEED_VOYAGER_1 = 17.0; // Interstellar departure speed (km/s)
        public const double SPEED_JETLINER = 900.0 / 3600.0; // 0.25 km/s (900 km/h)

        public static double GetLightTransitSeconds(double distanceKm)
        {
            return distanceKm / C_KM_S;
        }

        public static double GetTransitSeconds(double distanceKm, double velocityKmS)
        {
            if (velocityKmS <= 0) return double.PositiveInfinity;
            return distanceKm / velocityKmS;
        }

        public static double GetSpanKmFromZoom(float z)
        {
            z = Mathf.Clamp(z, 1.0f, 4.0f);
            if (z <= 2.0f)
            {
                float t = (z - 1.0f);
                double logMin = Math.Log10(STAGE_1_SOLAR_KM);
                double logMax = Math.Log10(STAGE_2_GALAXY_KM);
                return Math.Pow(10.0, logMin * (1.0 - t) + logMax * t);
            }
            else if (z <= 3.0f)
            {
                float t = (z - 2.0f);
                double logMin = Math.Log10(STAGE_2_GALAXY_KM);
                double logMax = Math.Log10(STAGE_3_LOCAL_KM);
                return Math.Pow(10.0, logMin * (1.0 - t) + logMax * t);
            }
            else
            {
                float t = (z - 3.0f);
                double logMin = Math.Log10(STAGE_3_LOCAL_KM);
                double logMax = Math.Log10(STAGE_4_UNIVERSE_KM);
                return Math.Pow(10.0, logMin * (1.0 - t) + logMax * t);
            }
        }

        public static string FormatTime(double seconds) => FormatDuration(seconds);
        public static string FormatSpan(double distanceKm, UnitSystem unitSystem = UnitSystem.Kilometers) => FormatDistanceSpan(distanceKm, unitSystem);

        public static string FormatDuration(double seconds)
        {
            if (double.IsInfinity(seconds) || seconds < 0) return "N/A";

            if (seconds < 60.0)
            {
                return $"{seconds:F2} Seconds";
            }
            if (seconds < 3600.0)
            {
                int m = (int)(seconds / 60.0);
                double s = seconds % 60.0;
                return $"{m}m {s:F1}s";
            }
            if (seconds < 86400.0)
            {
                int h = (int)(seconds / 3600.0);
                int m = (int)((seconds % 3600.0) / 60.0);
                int s = (int)(seconds % 60.0);
                return $"{h}h {m}m {s}s";
            }
            if (seconds < 365.25 * 86400.0)
            {
                double days = seconds / 86400.0;
                return $"{days:F1} Earth Days";
            }

            double years = seconds / (365.25 * 86400.0);
            if (years < 10) return $"{years:F2} Years";
            if (years < 1e6)
            {
                return $"{years:N0} Years";
            }
            if (years < 1e9)
            {
                double myr = years / 1e6;
                return $"{myr:F2} Million Years";
            }

            double byr = years / 1e9;
            return $"{byr:F1} Billion Years";
        }

        public static string FormatCompactNumber(double value)
        {
            double abs = Math.Abs(value);
            if (abs < 1e6) return $"{value:N0}";
            if (abs < 1e9) return $"{value / 1e6:0.#}M";
            if (abs < 1e12) return $"{value / 1e9:0.##}B";
            if (abs < 1e15) return $"{value / 1e12:0.##}T";
            int exp = (int)Math.Floor(Math.Log10(abs));
            double mantissa = value / Math.Pow(10.0, exp);
            return $"{mantissa:0.00}×10^{exp}";
        }

        public static string FormatRawDistance(double distanceKm, UnitSystem unitSystem)
        {
            double mi = distanceKm * KM_TO_MILES;
            return unitSystem switch
            {
                UnitSystem.Miles => $"{FormatCompactNumber(mi)} mi",
                UnitSystem.Dual => $"{FormatCompactNumber(distanceKm)} km ({FormatCompactNumber(mi)} mi)",
                _ => $"{FormatCompactNumber(distanceKm)} km"
            };
        }

        public static string FormatSpeed(double speedKmS, UnitSystem unitSystem, string craftType)
        {
            double miS = speedKmS * KM_TO_MILES;
            double kmH = speedKmS * 3600.0;
            double mph = miS * 3600.0;

            if (craftType == "photon")
            {
                return unitSystem switch
                {
                    UnitSystem.Miles => "Photon (Speed of Light, 1.0c • 186,282 mi/s)",
                    UnitSystem.Dual => "Photon (Speed of Light, 1.0c • 299,792 km/s | 186,282 mi/s)",
                    _ => "Photon (Speed of Light, 1.0c • 299,792 km/s)"
                };
            }
            else if (craftType == "relativistic")
            {
                return unitSystem switch
                {
                    UnitSystem.Miles => "Relativistic Craft (0.10c • 18,628 mi/s)",
                    UnitSystem.Dual => "Relativistic Craft (0.10c • 29,979 km/s | 18,628 mi/s)",
                    _ => "Relativistic Craft (0.10c • 29,979 km/s)"
                };
            }
            else if (craftType == "parker")
            {
                return unitSystem switch
                {
                    UnitSystem.Miles => $"Parker Solar Probe ({mph:N0} mph / {miS:F1} mi/s)",
                    UnitSystem.Dual => $"Parker Solar Probe (192 km/s [{mph:N0} mph])",
                    _ => "Parker Solar Probe (192 km/s • 691,200 km/h)"
                };
            }
            else if (craftType == "voyager")
            {
                return unitSystem switch
                {
                    UnitSystem.Miles => $"Voyager 1 ({mph:N0} mph / {miS:F1} mi/s)",
                    UnitSystem.Dual => $"Voyager 1 (17 km/s [{mph:N0} mph])",
                    _ => "Voyager 1 (17 km/s • 61,200 km/h)"
                };
            }
            else if (craftType == "jetliner")
            {
                return unitSystem switch
                {
                    UnitSystem.Miles => "Commercial Airliner (560 mph)",
                    UnitSystem.Dual => "Commercial Airliner (900 km/h [560 mph])",
                    _ => "Commercial Airliner (900 km/h • 250 m/s)"
                };
            }

            return craftType;
        }

        public static string FormatVelocity(double kmPerSecond, UnitSystem units)
        {
            string metric = kmPerSecond.ToString("N2") + " km/s";
            string imperial = (kmPerSecond * KM_TO_MILES).ToString("N2") + " mi/s";
            return units == UnitSystem.Miles ? imperial : units == UnitSystem.Dual ? metric + " / " + imperial : metric;
        }

        public static string FormatDistanceSpan(double distanceKm, UnitSystem unitSystem = UnitSystem.Kilometers)
        {
            double mi = distanceKm * KM_TO_MILES;

            if (distanceKm < LY_KM * 0.1)
            {
                double lh = distanceKm / LH_KM;
                double au = distanceKm / AU_KM;
                return unitSystem switch
                {
                    UnitSystem.Miles => $"{lh:F2} Light-Hours ({au:F1} AU • {FormatCompactNumber(mi)} mi)",
                    UnitSystem.Dual => $"{lh:F2} Light-Hours ({au:F1} AU • {FormatCompactNumber(distanceKm)} km / {FormatCompactNumber(mi)} mi)",
                    _ => $"{lh:F2} Light-Hours ({au:F1} AU • {FormatCompactNumber(distanceKm)} km)"
                };
            }
            if (distanceKm <= MLY_KM * 0.100001)
            {
                double ly = distanceKm / LY_KM;
                return unitSystem switch
                {
                    UnitSystem.Miles => $"{ly:N0} Light-Years ({FormatCompactNumber(mi)} mi)",
                    UnitSystem.Dual => $"{ly:N0} Light-Years ({FormatCompactNumber(distanceKm)} km | {FormatCompactNumber(mi)} mi)",
                    _ => $"{ly:N0} Light-Years ({FormatCompactNumber(distanceKm)} km)"
                };
            }
            if (distanceKm < GLY_KM * 0.1)
            {
                double mly = distanceKm / MLY_KM;
                return unitSystem switch
                {
                    UnitSystem.Miles => $"{mly:F2} Million Light-Years ({FormatCompactNumber(mi)} mi)",
                    UnitSystem.Dual => $"{mly:F2} Million Light-Years ({FormatCompactNumber(distanceKm)} km | {FormatCompactNumber(mi)} mi)",
                    _ => $"{mly:F2} Million Light-Years ({FormatCompactNumber(distanceKm)} km)"
                };
            }

            double gly = distanceKm / GLY_KM;
            return unitSystem switch
            {
                UnitSystem.Miles => $"{gly:F1} Billion Light-Years ({FormatCompactNumber(mi)} mi)",
                UnitSystem.Dual => $"{gly:F1} Billion Light-Years ({FormatCompactNumber(distanceKm)} km | {FormatCompactNumber(mi)} mi)",
                _ => $"{gly:F1} Billion Light-Years ({FormatCompactNumber(distanceKm)} km)"
            };
        }

        public static string GetLightPulseMilestone(int stage, double distanceKm)
        {
            if (distanceKm <= 0) return "Ready at origin";
            if (stage == 1)
            {
                double au = distanceKm / AU_KM;
                if (au < 0.39) return "Leaving solar photosphere";
                if (au < 0.72) return "Passing Mercury · 3.2 light-min";
                if (au < 1.00) return "Passing Venus · 6.0 light-min";
                if (au < 1.52) return "Crossing Earth & Moon · 8.3 light-min";
                if (au < 2.77) return "Passing Mars · 12.7 light-min";
                if (au < 5.20) return "Crossing Asteroid Belt · 23 light-min";
                if (au < 9.54) return "Passing Jupiter · 43.3 light-min";
                if (au < 19.19) return "Passing Saturn & Rings · 1h 19m";
                if (au < 30.07) return "Passing Uranus · 2h 40m";
                return "Crossing Neptune & Kuiper Belt · 4h 10m+";
            }
            if (stage == 2)
            {
                double ly = distanceKm / LY_KM;
                if (ly < 10000) return "Leaving Orion Spur";
                if (ly < 26000) return "Crossing Sagittarius Arm";
                if (ly < 55000) return "Passing Galactic Core · 26,000 ly";
                if (ly < 85000) return "Spanning Perseus & Outer Arms";
                return "Reaching Milky Way rim · 100,000 ly";
            }
            if (stage == 3)
            {
                double mly = distanceKm / MLY_KM;
                if (mly < 2.5) return "Crossing Milky Way halo";
                if (mly < 3.0) return "Reaching Andromeda (M31) · 2.5M ly";
                if (mly < 6.5) return "Passing Triangulum (M33) · 3.0M ly";
                return "Spanning Local Group · 10M ly";
            }
            double gly = distanceKm / GLY_KM;
            if (gly < 5.0) return "Leaving Laniakea Supercluster";
            if (gly < 30.0) return "Traversing Cosmic Web filaments";
            if (gly < 70.0) return "Crossing deep-field galaxy epoch";
            return "Approaching Particle Horizon · 93B ly";
        }

        public static string FormatCameraRange(int stage, float cameraDistance, UnitSystem units)
        {
            float d = Mathf.Max(0.1f, cameraDistance);
            if (stage == 1)
            {
                // Stage 1 schematic calibration: 225 scene units spans ~60.14 AU
                double au = d * (60.14 / 225.0);
                if (au < 0.25) return "Range ~" + FormatRawDistance(au * AU_KM, units);
                return $"Range ~{au:0.0} AU";
            }
            if (stage == 2)
            {
                double ly = d * (100000.0 / 235.0);
                return $"Range ~{ly:N0} ly";
            }
            if (stage == 3)
            {
                double mly = d * (10.0 / 220.0);
                return $"Range ~{mly:0.0}M ly";
            }
            double gly = d * (93.0 / 240.0);
            return $"Range ~{gly:0.0}B ly";
        }
    }
}
