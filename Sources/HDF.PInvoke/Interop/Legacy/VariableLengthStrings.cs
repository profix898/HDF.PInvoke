using System;

namespace HDF.PInvoke
{
    /// <summary>Provides array storage and pointer decoding without a span dependency.</summary>
    internal readonly unsafe ref partial struct VariableLengthStrings
    {
        private readonly TransferMode mode;
        private readonly string?[]? source;

        /// <summary>Borrows the caller's array for a synchronous write.</summary>
        private VariableLengthStrings(string?[] values)
        {
            mode = TransferMode.WriteStrings;
            source = values;
        }

        /// <summary>Decodes each non-null pointer using the strict UTF-8 decoder.</summary>
        private static string?[] Decode(IntPtr[] pointers, int count)
        {
            var result = new string?[count];
            for (int i = 0; i < count; i++)
            {
                var bytes = (byte*)pointers[i];
                if (bytes == null) continue;

                int length = 0;
                while (bytes[length] != 0)
                {
                    length = checked(length + 1);
                }

                result[i] = Encoding.GetString(bytes, length);
            }

            return result;
        }
    }
}
