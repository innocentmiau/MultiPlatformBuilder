using System;
using UnityEngine;

namespace MultiPlatformBuilder
{

    /*
     * The text of a build error is the one thing the tool used to throw away. Unity clears the console on a domain
     * reload, and switching the active platform causes one, so with Switch Platform Per Build on, everything the
     * failing build logged is gone by the time the sequence has switched back and the window says it failed.
     * The count survived in the report and the reason did not, which left reproducing the build by hand as the
     * only way to read it. Keeping the message text in the report is what makes that unnecessary.
     */
    /// <summary>
    /// One message Unity logged while building, with the build step it came from.
    /// </summary>
    [Serializable]
    public class BuildMessageEntry
    {

        [SerializeField] private string stepName;
        [SerializeField] private LogType type;
        [SerializeField] private string content;

        public string StepName => stepName;
        public LogType Type => type;
        public string Content => content;

        public bool IsError => IsErrorType(type);

        public BuildMessageEntry() { }

        public BuildMessageEntry(string stepName, LogType type, string content)
        {
            this.stepName = stepName;
            this.type = type;
            this.content = content;
        }

        /// <summary>
        /// Whether a log type is one that stops a build rather than one that only warns about it.
        /// </summary>
        /// <param name="type">The type Unity logged the message under.</param>
        /// <returns>True for errors, exceptions and failed assertions.</returns>
        public static bool IsErrorType(LogType type) =>
            type == LogType.Error || type == LogType.Exception || type == LogType.Assert;
    }
}
