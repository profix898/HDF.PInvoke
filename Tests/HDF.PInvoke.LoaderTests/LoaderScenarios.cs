using System;
using System.IO;
using System.Reflection;
using System.Runtime.Loader;
using HDF.PInvoke;

/// <summary>
/// Exercises loader state transitions in isolated processes so one scenario cannot initialize another.
/// </summary>
internal static class LoaderScenarios
{
    /// <summary>
    /// Registers a collectable callback and returns a weak reference for shutdown lifetime checks.
    /// </summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static WeakReference RegisterShutdownCallback()
    {
        // A captured value prevents the compiler from caching the delegate for process lifetime.
        var marker = Guid.NewGuid().ToString();
        H5L.traverse_func_t callback = (name, group, data, size, lapl, dxpl) => -marker.Length;
        var registration = new H5L.class_t { version = H5L.LINK_CLASS_T_VERS, id = (H5L.type_t)203, comment = "关闭", trav_func = callback };

        if (H5L.register(ref registration) < 0)
        {
            throw new Exception("Cannot register shutdown callback.");
        }

        return new WeakReference(callback);
    }

    /// <summary>
    /// Runs a requested loader scenario and indicates whether the arguments selected one.
    /// </summary>
    internal static bool Run(string[] args)
    {
        if (args.Length == 0)
        {
            return false;
        }

        if (args[0] == "--recover-typed")
        {
            LoaderRecovery.Verify();
            return true;
        }

        if (args[0] is "--recover-loader" or "--appcontext")
        {
            Action<string> configure = args[0] == "--appcontext"
                ? path => AppContext.SetData(NativeDependencies.NativePathSetting, path)
                : NativeDependencies.Configure;

            configure(Path.Combine(Path.GetTempPath(), "missing-hdf-" + Guid.NewGuid()));
            var rejected = false;

            try
            {
                H5.open();
            }
            catch (DllNotFoundException)
            {
                rejected = true;
            }

            if (!rejected)
            {
                throw new Exception("Missing native directory was accepted.");
            }

            var directory = Path.Combine(AppContext.BaseDirectory, "runtimes", NativeDependencies.RuntimeIdentifier, "native");

            if (!Directory.Exists(directory))
            {
                directory = AppContext.BaseDirectory;
            }

            configure(directory);

            if (H5.open() < 0)
            {
                throw new Exception("Corrected native configuration could not initialize.");
            }

            Console.WriteLine("PASS: corrected configuration recovers a failed direct initialization");

            return true;
        }

        if (args[0] == "--conflicting-core")
        {
            NativeDependencies.Configure(args[1]);
            if (H5.open() < 0) throw new Exception("Cannot initialize the selected core.");

            var directory = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString()));
            var other = Path.Combine(directory.FullName, "hdf5.dll");
            File.Copy(Path.Combine(args[1], "hdf5.dll"), other);
            var library = System.Runtime.InteropServices.NativeLibrary.Load(other);

            try
            {
                var size = UIntPtr.Zero;
                H5LT.dtype_to_text(H5T.NATIVE_INT, IntPtr.Zero, H5LT.lang_t.DDL, ref size);
                throw new Exception("A competing HDF5 core was accepted.");
            }
            catch (DllNotFoundException error) when (error.Message.IndexOf(other, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                Console.WriteLine("PASS: named the conflicting Windows core library");
                return true;
            }
            finally
            {
                System.Runtime.InteropServices.NativeLibrary.Free(library);
                File.Delete(other);
                directory.Delete();
            }
        }

        if (args[0] == "--implicit-close")
        {
            if (H5.atclose(_ => Console.WriteLine("PASS: HDF5 closed during managed process exit"), IntPtr.Zero) < 0)
            {
                throw new Exception("Cannot register exit callback.");
            }

            return true;
        }

        if (args[0] == "--registered-close")
        {
            if (H5T.NATIVE_INT < 0)
            {
                throw new Exception("Native datatype initialization failed.");
            }

            var callback = RegisterShutdownCallback();

            if (H5.close() < 0)
            {
                throw new Exception("Native shutdown failed.");
            }

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();

            if (callback.IsAlive)
            {
                throw new Exception("Shutdown retained a registered callback.");
            }

            var list = H5P.create(H5P.FILE_ACCESS);
            if (list < 0 || H5P.close(list) < 0 || H5T.get_size(H5T.NATIVE_INT).ToInt64() == 0 || H5E.FILE < 0)
            {
                throw new Exception("Predefined identifiers did not survive native shutdown.");
            }

            Console.WriteLine("PASS: library shutdown releases registered callbacks");

            return true;
        }

        if (args[0] == "--configure-first")
        {
            var directory = Path.Combine(AppContext.BaseDirectory, "runtimes", NativeDependencies.RuntimeIdentifier, "native");

            if (!Directory.Exists(directory))
            {
                directory = AppContext.BaseDirectory;
            }

            NativeDependencies.Configure(directory);

            if (H5.open() < 0)
            {
                throw new Exception("Configured first call failed");
            }

            Console.WriteLine("PASS: configuration precedes first native call");

            return true;
        }

        if (args[0] == "--concurrent-first")
        {
            // Race only the internal loader; concurrent calls into serial HDF5 are unsupported.
            var method = typeof(NativeDependencies).GetMethod("GetLibraryHandle", BindingFlags.NonPublic | BindingFlags.Static)
                ?? throw new Exception("Cannot find internal loader for the concurrency regression.");
            var load = (Func<bool, IntPtr>)method.CreateDelegate(typeof(Func<bool, IntPtr>));
            var handles = new IntPtr[16];
            System.Threading.Tasks.Parallel.For(0, handles.Length, index => handles[index] = load(false));

            foreach (var handle in handles)
            {
                if (handle == IntPtr.Zero || handle != handles[0])
                {
                    throw new Exception("Concurrent loading did not retain a single core library handle.");
                }
            }

            if (H5.open() < 0)
            {
                throw new Exception("Concurrent loader initialization failed");
            }

            Console.WriteLine("PASS: concurrent loader initialization");

            return true;
        }

        if (args[0] == "--missing-direct")
        {
            NativeDependencies.Configure(args[1]);

            try
            {
                H5.open();
            }
            catch (Exception error)
            {
                while (error is TypeInitializationException && error.InnerException != null)
                {
                    error = error.InnerException;
                }

                if (error is DllNotFoundException && error.Message.Contains(args[1], StringComparison.Ordinal))
                {
                    Console.WriteLine("PASS: direct binding obeys explicit path without system fallback");

                    return true;
                }

                throw;
            }

            throw new Exception("Direct binding bypassed loader validation");
        }

        if (args[0] == "--dont-atexit" || args[0] == "--late-dont-atexit")
        {
            if (args[0] == "--dont-atexit")
            {
                if (H5.dont_atexit() != 0 || H5.dont_atexit() >= 0)
                {
                    throw new Exception("Automatic shutdown opt-out must succeed exactly once before initialization");
                }
            }

            if (H5.open() < 0 || H5.dont_atexit() >= 0 || H5.close() < 0)
            {
                throw new Exception("Late shutdown opt-out or explicit shutdown behaved incorrectly");
            }

            Console.WriteLine("PASS: automatic shutdown opt-out ordering");

            return true;
        }

        if (args[0] == "--missing" || args[0] == "--invalid")
        {
            NativeDependencies.Configure(args[1]);

            try
            {
                H5.open();
            }
            catch (DllNotFoundException e)
            {
                if (!e.Message.Contains(args[1], StringComparison.Ordinal))
                {
                    throw;
                }

                Console.WriteLine("PASS: explicit invalid directory fails without fallback");

                return true;
            }

            throw new Exception("Invalid explicit library location unexpectedly succeeded");
        }

        if (args[0] == "--relative")
        {
            try
            {
                NativeDependencies.Configure("relative/native");
            }
            catch (ArgumentException)
            {
                Console.WriteLine("PASS: relative configuration rejected");

                return true;
            }

            throw new Exception("Relative native directory accepted");
        }

        if (args[0] == "--stock")
        {
            NativeDependencies.Configure(args[1]);

            // A negative index fails before the destination is accessed.
            if (H5IM.get_palette(0, "image", -1, new IntPtr(1)) != -1)
            {
                throw new Exception("Missing adapter changed the validation status.");
            }

            try
            {
                H5E.push(0, "test", "test", 0, 0, 0, 0, "message");
            }
            catch (EntryPointNotFoundException)
            {
                Console.WriteLine("PASS: optional adapter absent, explicit push reports missing export");
                return true;
            }

            throw new Exception("Explicit push unexpectedly succeeded without the adapter.");
        }

        if (args[0] == "--incompatible")
        {
            NativeDependencies.Configure(args[1]);

            try
            {
                H5.open();
            }
            catch (NotSupportedException e)
            {
                if (!e.Message.Contains("1.10.0", StringComparison.Ordinal))
                {
                    throw;
                }

                Console.WriteLine("PASS: incompatible HDF5 rejected before binding globals");

                return true;
            }

            throw new Exception("An incompatible HDF5 version was accepted");
        }

        if (args[0] == "--context")
        {
            var reference = ExercisePlugin();
            for (int attempt = 0; reference.IsAlive && attempt < 10; attempt++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }

            if (reference.IsAlive)
            {
                throw new Exception("The binding retained the collectible plugin context after cleanup.");
            }

            Console.WriteLine("PASS: private managed AssemblyLoadContext resolves functions and globals and unloads");

            return true;
        }

        return false;
    }

    /// <summary>Keeps reflection and binding references off the stack during the unload check.</summary>
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static WeakReference ExercisePlugin()
    {
        // Load a separate managed binding instance, as a plugin host would.
        var context = new AssemblyLoadContext("HDF5 plugin regression", isCollectible: true);
        var plugin = context.LoadFromAssemblyPath(Path.Combine(AppContext.BaseDirectory, "HDF.PInvoke.dll"));
        var propertyLists = plugin.GetType("HDF.PInvoke.H5P", throwOnError: true);
        var cls = (long)propertyLists.GetProperty("FILE_ACCESS").GetValue(null);
        var plist = (long)propertyLists.GetMethod("create", new[] { typeof(long) }).Invoke(null, new object[] { cls });

        if (plist < 0)
        {
            throw new Exception("Property list failed in plugin load context");
        }

        var status = (int)propertyLists.GetMethod("close").Invoke(null, new object[] { plist });

        if (status < 0)
        {
            throw new Exception("Property list cleanup failed in plugin load context");
        }

        var reference = new WeakReference(context, trackResurrection: true);
        context.Unload();
        return reference;
    }
}
