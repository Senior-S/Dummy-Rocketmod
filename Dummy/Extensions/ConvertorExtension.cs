using System;

namespace Dummy.Extensions
{
    public static class ConvertorExtension
    {
        public static byte[] GetBytes(this string? data)
        {
            if (data is null)
            {
                return Array.Empty<byte>();
            }

            int length = (data.Length + 1) / 3;
            byte[] array = new byte[length];
            for (int i = 0; i < length; i++)
            {
                array[i] = Convert.ToByte(data.Substring(3 * i, 2), 16);
            }
            return array;
        }
    }
}
