using System;
using System.Collections.Generic;
using System.IO;
using Server;
using Server.Engines.Events;

namespace Server.Events
{
    public enum HolidayEventType
    {
        Halloween,
        Christmas,
        Valentine
    }

    public static class HolidayEventScheduler
    {
        private struct MonthDay
        {
            public int Month;
            public int Day;

            public MonthDay( int month, int day )
            {
                Month = month;
                Day = day;
            }
        }

        private static readonly TimeSpan CheckInterval = TimeSpan.FromMinutes( 1.0 );

        private static Dictionary<string, string> m_Config;
        private static Timer m_Timer;
        private static bool m_Started;

        private static bool m_HalloweenActive;
        private static bool m_ChristmasActive;
        private static bool m_ValentineActive;

        public static bool HalloweenActive { get { return m_HalloweenActive; } }
        public static bool ChristmasActive { get { return m_ChristmasActive; } }
        public static bool ValentineActive { get { return m_ValentineActive; } }

        public static void Initialize()
        {
            if ( m_Started )
                return;

            m_Started = true;
            m_Timer = Timer.DelayCall( TimeSpan.FromSeconds( 5.0 ), CheckInterval, new TimerCallback( OnTimer ) );
        }

        private static void OnTimer()
        {
            UpdateState( DateTime.Now );
        }

        public static void UpdateState( DateTime now )
        {
            SetHalloweenActive( IsActive( HolidayEventType.Halloween, now ) );
            SetChristmasActive( IsActive( HolidayEventType.Christmas, now ) );
            SetValentineActive( IsActive( HolidayEventType.Valentine, now ) );
        }

        private static void SetHalloweenActive( bool active )
        {
            if ( m_HalloweenActive == active )
                return;

            m_HalloweenActive = active;

            TrickOrTreat.SetActive( active );
            PumpkinPatchSpawner.SetActive( active );
            HalloweenHauntings.SetActive( active );

            Console.WriteLine( "[HolidayEvents] Halloween event {0}.", active ? "started" : "stopped" );
        }

        private static void SetChristmasActive( bool active )
        {
            if ( m_ChristmasActive == active )
                return;

            m_ChristmasActive = active;
            Console.WriteLine( "[HolidayEvents] Christmas event {0}.", active ? "started" : "stopped" );
        }

        private static void SetValentineActive( bool active )
        {
            if ( m_ValentineActive == active )
                return;

            m_ValentineActive = active;
            Console.WriteLine( "[HolidayEvents] Valentine event {0}.", active ? "started" : "stopped" );
        }

        public static bool IsActive( HolidayEventType type, DateTime now )
        {
            if ( !IsTypeEnabled( type ) )
                return false;

            DateTime start, end;
            return TryGetActiveSeason( type, now, out start, out end );
        }

        public static bool TryGetActiveSeason( HolidayEventType type, DateTime now, out DateTime start, out DateTime endExclusive )
        {
            start = DateTime.MinValue;
            endExclusive = DateTime.MinValue;

            if ( !IsTypeEnabled( type ) )
                return false;

            DateTime s, e;
            if ( !FindSeasonBounds( type, now, out s, out e ) )
                return false;

            if ( now >= s && now < e )
            {
                start = s;
                endExclusive = e;
                return true;
            }

            return false;
        }

        public static void GetSeasonBoundsOrNext( HolidayEventType type, DateTime now, out DateTime start, out DateTime endExclusive )
        {
            FindSeasonBounds( type, now, out start, out endExclusive );
        }

        public static DateTime GetSeasonStart( HolidayEventType type, DateTime now )
        {
            DateTime start, end;
            FindSeasonBounds( type, now, out start, out end );
            return start;
        }

        private static bool FindSeasonBounds( HolidayEventType type, DateTime now, out DateTime start, out DateTime endExclusive )
        {
            MonthDay startDate = GetConfiguredDate( type, true, GetDefaultStart( type ) );
            MonthDay endDate = GetConfiguredDate( type, false, GetDefaultEnd( type ) );

            DateTime nextStart = DateTime.MaxValue;
            DateTime nextEnd = DateTime.MaxValue;

            for ( int year = now.Year - 1; year <= now.Year + 2; ++year )
            {
                DateTime s = MakeDate( year, startDate );
                DateTime e = MakeDate( year, endDate );

                if ( e < s )
                    e = MakeDate( year + 1, endDate );

                DateTime endEx = e.AddDays( 1.0 );

                if ( now >= s && now < endEx )
                {
                    start = s;
                    endExclusive = endEx;
                    return true;
                }

                if ( s > now && s < nextStart )
                {
                    nextStart = s;
                    nextEnd = endEx;
                }
            }

            if ( nextStart != DateTime.MaxValue )
            {
                start = nextStart;
                endExclusive = nextEnd;
                return true;
            }

            start = DateTime.MinValue;
            endExclusive = DateTime.MinValue;
            return false;
        }

        private static DateTime MakeDate( int year, MonthDay md )
        {
            int day = Math.Min( md.Day, DateTime.DaysInMonth( year, md.Month ) );
            return new DateTime( year, md.Month, day );
        }

        private static MonthDay GetDefaultStart( HolidayEventType type )
        {
            switch ( type )
            {
                case HolidayEventType.Halloween: return new MonthDay( 10, 24 );
                case HolidayEventType.Christmas: return new MonthDay( 12, 24 );
                case HolidayEventType.Valentine: return new MonthDay( 2, 1 );
                default: return new MonthDay( 1, 1 );
            }
        }

        private static MonthDay GetDefaultEnd( HolidayEventType type )
        {
            switch ( type )
            {
                case HolidayEventType.Halloween: return new MonthDay( 11, 15 );
                case HolidayEventType.Christmas: return new MonthDay( 1, 1 );
                case HolidayEventType.Valentine: return new MonthDay( 2, 29 );
                default: return new MonthDay( 1, 1 );
            }
        }

        private static MonthDay GetConfiguredDate( HolidayEventType type, bool start, MonthDay defaultValue )
        {
            string key = String.Format( "HolidayEvents.{0}.{1}", type, start ? "Start" : "End" );
            string value = GetConfigValue( key );

            if ( String.IsNullOrEmpty( value ) )
                return defaultValue;

            string[] parts = value.Split( new char[] { '-', '/', '.' }, StringSplitOptions.RemoveEmptyEntries );

            if ( parts.Length != 2 )
                return defaultValue;

            int month, day;
            if ( !Int32.TryParse( parts[0].Trim(), out month ) || !Int32.TryParse( parts[1].Trim(), out day ) )
                return defaultValue;

            if ( month < 1 || month > 12 || day < 1 || day > 31 )
                return defaultValue;

            return new MonthDay( month, day );
        }

        private static bool IsTypeEnabled( HolidayEventType type )
        {
            if ( !GetBool( "HolidayEvents.Enabled", true ) )
                return false;

            return GetBool( String.Format( "HolidayEvents.{0}.Enabled", type ), true );
        }

        private static bool GetBool( string key, bool defaultValue )
        {
            string value = GetConfigValue( key );

            if ( String.IsNullOrEmpty( value ) )
                return defaultValue;

            bool parsed;
            if ( Boolean.TryParse( value, out parsed ) )
                return parsed;

            if ( value == "1" || value.Equals( "yes", StringComparison.OrdinalIgnoreCase ) )
                return true;

            if ( value == "0" || value.Equals( "no", StringComparison.OrdinalIgnoreCase ) )
                return false;

            return defaultValue;
        }

        private static string GetConfigValue( string key )
        {
            EnsureConfig();

            string value;
            if ( m_Config.TryGetValue( key, out value ) )
                return value;

            int dot = key.LastIndexOf( '.' );
            if ( dot >= 0 && dot + 1 < key.Length )
            {
                string shortKey = key.Substring( dot + 1 );
                if ( m_Config.TryGetValue( shortKey, out value ) )
                    return value;
            }

            return null;
        }

        private static void EnsureConfig()
        {
            if ( m_Config != null )
                return;

            m_Config = new Dictionary<string, string>( StringComparer.OrdinalIgnoreCase );

            try
            {
                string path = Path.Combine( Core.BaseDirectory, "Config/HolidayEvents.cfg" );

                if ( !File.Exists( path ) )
                    return;

                using ( StreamReader reader = new StreamReader( path ) )
                {
                    string line;

                    while ( ( line = reader.ReadLine() ) != null )
                    {
                        line = line.Trim();

                        if ( line.Length == 0 || line.StartsWith( "#" ) )
                            continue;

                        int eq = line.IndexOf( '=' );
                        if ( eq <= 0 )
                            continue;

                        string key = line.Substring( 0, eq ).Trim();
                        string value = line.Substring( eq + 1 ).Trim();

                        int comment = value.IndexOf( '#' );
                        if ( comment >= 0 )
                            value = value.Substring( 0, comment ).Trim();

                        m_Config[key] = value;
                    }
                }
            }
            catch
            {
            }
        }
    }
}
