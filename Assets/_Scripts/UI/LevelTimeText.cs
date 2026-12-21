namespace Assets._Scripts.UI
{
    internal static class LevelTimeText
    {
        public const int BufferSize = 16;

        public static string PersonalBest(int centiseconds)
        {
            if (centiseconds <= 0)
            {
                return "--:--.--";
            }

            var buffer = new char[BufferSize];
            int length = Write(buffer, centiseconds);
            return new string(buffer, 0, length);
        }

        // Reuse the buffer for both TMP labels, including attempts longer than one hour.
        public static int Write(char[] buffer, int centiseconds)
        {
            int minutes = centiseconds / 6000;
            minutes.TryFormat(buffer, out int length, "00");
            buffer[length++] = ':';
            int seconds = centiseconds / 100 % 60;
            buffer[length++] = (char)('0' + seconds / 10);
            buffer[length++] = (char)('0' + seconds % 10);
            buffer[length++] = '.';
            buffer[length++] = (char)('0' + centiseconds / 10 % 10);
            buffer[length++] = (char)('0' + centiseconds % 10);
            return length;
        }
    }
}
