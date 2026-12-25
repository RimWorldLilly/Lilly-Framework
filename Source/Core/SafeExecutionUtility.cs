using System;
using System.Collections.Generic;
using Verse;

namespace Lilly.Framework.Core
{
    /// <summary>
    /// Runs optional or independently recoverable work behind an exception boundary.
    /// Callers must inspect the return value and must not use this to disguise failed required work.
    /// </summary>
    public static class SafeExecutionUtility
    {
        private static readonly HashSet<string> ReportedFailures =
            new HashSet<string>(StringComparer.Ordinal);
        private static readonly object ReportLock = new object();

        /// <summary>
        /// Runs an Action and returns true only when it completes without throwing.
        /// Exceptions are logged and isolated; they are not rethrown.
        /// </summary>
        public static bool TryRun(
            string operation,
            Action action,
            object subject = null,
            string logSource = "Lilly Framework",
            bool logOnce = true)
        {
            if (action == null)
                throw new ArgumentNullException(nameof(action));

            try
            {
                action();
                return true;
            }
            catch (Exception exception)
            {
                Report(operation, subject, logSource, exception, logOnce);
                return false;
            }
        }

        /// <summary>
        /// Runs a value-producing operation. On failure, assigns the supplied fallback to result.
        /// The return value indicates whether the operation completed successfully.
        /// </summary>
        public static bool TryRun<T>(
            string operation,
            Func<T> action,
            out T result,
            T fallback = default(T),
            object subject = null,
            string logSource = "Lilly Framework",
            bool logOnce = true)
        {
            if (action == null)
                throw new ArgumentNullException(nameof(action));

            try
            {
                result = action();
                return true;
            }
            catch (Exception exception)
            {
                result = fallback;
                Report(operation, subject, logSource, exception, logOnce);
                return false;
            }
        }

        private static void Report(
            string operation,
            object subject,
            string logSource,
            Exception exception,
            bool logOnce)
        {
            string safeSource = string.IsNullOrWhiteSpace(logSource)
                ? "Lilly Framework"
                : logSource.Trim();
            string safeOperation = string.IsNullOrWhiteSpace(operation)
                ? "Unknown operation"
                : operation.Trim();
            string subjectDescription = DescribeSubject(subject);

            if (logOnce)
            {
                string key = safeSource + "\u001f" + safeOperation + "\u001f"
                    + subjectDescription + "\u001f" + exception.GetType().FullName;
                lock (ReportLock)
                {
                    if (!ReportedFailures.Add(key))
                        return;
                }
            }

            string subjectText = string.IsNullOrWhiteSpace(subjectDescription)
                ? string.Empty
                : " for " + subjectDescription;

            Log.Error("[" + safeSource + "] " + safeOperation + " failed" + subjectText
                + ". The failure was isolated so independent work can continue.\n" + exception);
        }

        private static string DescribeSubject(object subject)
        {
            if (subject == null)
                return string.Empty;
            if (subject is Def def)
                return DefIdentity.GetKey(def);
            if (subject is Thing thing)
            {
                string defKey = thing.def == null ? "Thing" : DefIdentity.GetKey(thing.def);
                return defKey + " [" + thing.ThingID + "]";
            }
            if (subject is string text)
                return text;

            try
            {
                return subject.ToString() ?? subject.GetType().FullName;
            }
            catch
            {
                return subject.GetType().FullName;
            }
        }
    }
}
