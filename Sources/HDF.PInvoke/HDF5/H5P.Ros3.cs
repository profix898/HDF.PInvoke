using System;
using System.Runtime.InteropServices;
using System.Text;
#if NETSTANDARD2_0
using NativeLibrary = HDF.PInvoke.LegacyNativeLibrary;
#endif

namespace HDF.PInvoke
{
    public unsafe sealed partial class H5FD
    {
        /// <summary>Configuration version required by the read-only S3 driver.</summary>
        public const int CURR_ROS3_FAPL_T_VERSION = 1;

        /// <summary>Maximum UTF-8 region length in bytes, excluding the terminator.</summary>
        public const int ROS3_MAX_REGION_LEN = 32;

        /// <summary>Maximum access key ID length in bytes, excluding the terminator.</summary>
        public const int ROS3_MAX_SECRET_ID_LEN = 128;

        /// <summary>Maximum secret key length in bytes, excluding the terminator.</summary>
        public const int ROS3_MAX_SECRET_KEY_LEN = 128;

        /// <summary>Maximum session token length in bytes, excluding the terminator.</summary>
        public const int ROS3_MAX_SECRET_TOK_LEN = 4096;

        /// <summary>Inline native ROS3 configuration. Treat copies as credentials when authentication is enabled.</summary>
        [StructLayout(LayoutKind.Sequential)]
        public struct ros3_fapl_t
        {
            /// <summary>Set to <see cref="CURR_ROS3_FAPL_T_VERSION"/>.</summary>
            public int version;

            /// <summary>Zero for anonymous access or one for authenticated requests.</summary>
            public byte authenticate;

            /// <summary>Null-terminated UTF-8 AWS region.</summary>
            public fixed byte aws_region[ROS3_MAX_REGION_LEN + 1];

            /// <summary>Null-terminated access key ID.</summary>
            public fixed byte secret_id[ROS3_MAX_SECRET_ID_LEN + 1];

            /// <summary>Null-terminated secret access key.</summary>
            public fixed byte secret_key[ROS3_MAX_SECRET_KEY_LEN + 1];
        }

        /// <summary>Loads the selected native core and checks for the optional read-only S3 driver.</summary>
        /// <remarks>Configure any private native directory before this call. No network request is made.</remarks>
        public static bool is_ros3_available() =>
            NativeLibrary.TryGetExport(NativeDependencies.GetLibraryHandle(false), "H5Pset_fapl_ros3", out _);
    }

    public unsafe sealed partial class H5P
    {
        // HDF5 2.3.0 does not safely handle an absent token or a longer replacement on a copied FAPL.
        private const string Ros3TokenProperty = "ros3_token_prop";

        /// <summary>Selects the read-only S3 driver on a file access property list.</summary>
        /// <returns>Nonnegative on success, negative on HDF5 failure.</returns>
        /// <exception cref="PlatformNotSupportedException">The selected native core lacks ROS3.</exception>
        public static int set_fapl_ros3(long fapl_id, ref H5FD.ros3_fapl_t config)
        {
            fixed (H5FD.ros3_fapl_t* p = &config)
            {
                if (p->authenticate > 1 || !IsRos3Terminated(p->aws_region, H5FD.ROS3_MAX_REGION_LEN) ||
                    !IsRos3Terminated(p->secret_id, H5FD.ROS3_MAX_SECRET_ID_LEN) || !IsRos3Terminated(p->secret_key, H5FD.ROS3_MAX_SECRET_KEY_LEN))
                {
                    throw new ArgumentException("Expected a boolean authentication flag and terminated ROS3 fields.", nameof(config));
                }

                return ((delegate* unmanaged[Cdecl]<long, H5FD.ros3_fapl_t*, int>)Ros3Export("H5Pset_fapl_ros3"))(fapl_id, p);
            }
        }

        /// <summary>Reads the ROS3 configuration, including any credentials, from a file access property list.</summary>
        /// <returns>Nonnegative on success, negative on failure.</returns>
        /// <exception cref="PlatformNotSupportedException">The selected native core lacks the required ROS3 entry point.</exception>
        public static int get_fapl_ros3(long fapl_id, out H5FD.ros3_fapl_t config)
        {
            config = default;
            fixed (H5FD.ros3_fapl_t* p = &config)
            {
                return ((delegate* unmanaged[Cdecl]<long, H5FD.ros3_fapl_t*, int>)Ros3Export("H5Pget_fapl_ros3"))(fapl_id, p);
            }
        }

        /// <summary>Sets the session token on a ROS3 property list. Use a fresh list when rotating credentials.</summary>
        /// <returns>Nonnegative on success, negative on failure.</returns>
        /// <exception cref="PlatformNotSupportedException">The selected native core lacks the required ROS3 entry point.</exception>
        /// <exception cref="InvalidOperationException">The property list already has a token.</exception>
        public static int set_fapl_ros3_token(long fapl_id, string token)
        {
            var set = (delegate* unmanaged[Cdecl]<long, byte*, int>)Ros3Export("H5Pset_fapl_ros3_token");
            int present = exist(fapl_id, Ros3TokenProperty);
            if (present < 0) return present;
            if (present > 0) throw new InvalidOperationException("Set a new ROS3 token on a fresh file access property list.");

            byte[] bytes = Ros3String(token, nameof(token), H5FD.ROS3_MAX_SECRET_TOK_LEN);
            try
            {
                fixed (byte* p = bytes)
                {
                    return set(fapl_id, p);
                }
            }
            finally
            {
                Array.Clear(bytes, 0, bytes.Length);
            }
        }

        /// <summary>Reads a possibly truncated, null-terminated UTF-8 token. Clears the buffer first and returns a negative status if unset.</summary>
        /// <returns>Nonnegative on success, negative on failure.</returns>
        /// <exception cref="PlatformNotSupportedException">The selected native core lacks the required ROS3 entry point.</exception>
        public static int get_fapl_ros3_token(long fapl_id, byte[] token)
        {
            var get = (delegate* unmanaged[Cdecl]<long, nuint, byte*, int>)Ros3Export("H5Pget_fapl_ros3_token");
            ValidateRos3Buffer(token, nameof(token));
            Array.Clear(token, 0, token.Length);
            if (exist(fapl_id, Ros3TokenProperty) <= 0) return -1;

            fixed (byte* p = token)
            {
                return get(fapl_id, (nuint)token.Length, p);
            }
        }

        /// <summary>Sets a custom endpoint URL on a ROS3 file access property list.</summary>
        /// <returns>Nonnegative on success, negative on failure.</returns>
        /// <exception cref="PlatformNotSupportedException">The selected native core lacks the required ROS3 entry point.</exception>
        public static int set_fapl_ros3_endpoint(long fapl_id, string endpoint)
        {
            var set = (delegate* unmanaged[Cdecl]<long, byte*, int>)Ros3Export("H5Pset_fapl_ros3_endpoint");
            fixed (byte* p = Ros3String(endpoint, nameof(endpoint), int.MaxValue - 1))
            {
                return set(fapl_id, p);
            }
        }

        /// <summary>Reads the possibly truncated, null-terminated UTF-8 endpoint into a nonempty buffer.</summary>
        /// <returns>Nonnegative on success, negative on failure.</returns>
        /// <exception cref="PlatformNotSupportedException">The selected native core lacks the required ROS3 entry point.</exception>
        public static int get_fapl_ros3_endpoint(long fapl_id, byte[] endpoint)
        {
            var get = (delegate* unmanaged[Cdecl]<long, nuint, byte*, int>)Ros3Export("H5Pget_fapl_ros3_endpoint");
            ValidateRos3Buffer(endpoint, nameof(endpoint));
            fixed (byte* p = endpoint)
            {
                return get(fapl_id, (nuint)endpoint.Length, p);
            }
        }

        /// <summary>Sets the ROS3 block and cache sizes in bytes and whether the superblock stays cached.</summary>
        /// <returns>Nonnegative on success, negative on failure.</returns>
        /// <exception cref="PlatformNotSupportedException">The selected native core lacks the required ROS3 entry point.</exception>
        public static int set_fapl_ros3_block_caching(long fapl_id, nuint block_size, nuint block_cache_size, bool lock_superblock)
        {
            var set = (delegate* unmanaged[Cdecl]<long, nuint, nuint, byte, int>)Ros3Export("H5Pset_fapl_ros3_block_caching");
            return set(fapl_id, block_size, block_cache_size, lock_superblock ? (byte)1 : (byte)0);
        }

        /// <summary>Reads the ROS3 cache sizes in bytes and the superblock retention setting.</summary>
        /// <returns>Nonnegative on success, negative on failure.</returns>
        /// <exception cref="PlatformNotSupportedException">The selected native core lacks the required ROS3 entry point.</exception>
        public static int get_fapl_ros3_block_caching(long fapl_id, out nuint block_size, out nuint block_cache_size, out bool lock_superblock)
        {
            var get = (delegate* unmanaged[Cdecl]<long, nuint*, nuint*, byte*, int>)Ros3Export("H5Pget_fapl_ros3_block_caching");
            nuint block = 0, cache = 0;
            byte locked = 0;
            int status = get(fapl_id, &block, &cache, &locked);
            block_size = block;
            block_cache_size = cache;
            lock_superblock = locked != 0;
            return status;
        }

        /// <summary>Checks only the occupied prefix, allowing unused bytes after the terminator.</summary>
        private static bool IsRos3Terminated(byte* field, int maximumLength)
        {
            for (int i = 0; i <= maximumLength; i++)
            {
                if (field[i] == 0) return true;
            }

            return false;
        }

        /// <summary>Resolves each optional entry point on the same core that owns the property list.</summary>
        private static IntPtr Ros3Export(string symbol)
        {
            if (!NativeLibrary.TryGetExport(NativeDependencies.GetLibraryHandle(false), symbol, out var address))
            {
                throw new PlatformNotSupportedException($"The loaded HDF5 library does not export {symbol}. A ROS3-enabled build is required.");
            }

            return address;
        }

        /// <summary>Encodes one bounded, terminated C string without silently truncating embedded nulls.</summary>
        private static byte[] Ros3String(string value, string parameter, int limit)
        {
            if (value == null) throw new ArgumentNullException(parameter);
            if (value.IndexOf('\0') >= 0) throw new ArgumentException("Embedded nulls are not allowed.", parameter);

            int count = Encoding.UTF8.GetByteCount(value);
            if (count > limit) throw new ArgumentOutOfRangeException(parameter);

            var buffer = new byte[count + 1];
            Encoding.UTF8.GetBytes(value, 0, value.Length, buffer, 0);
            return buffer;
        }

        /// <summary>Reserves at least one byte for the native string terminator.</summary>
        private static void ValidateRos3Buffer(byte[] buffer, string parameter)
        {
            if (buffer == null) throw new ArgumentNullException(parameter);
            if (buffer.Length == 0) throw new ArgumentException("A terminator needs at least one byte.", parameter);
        }
    }
}
