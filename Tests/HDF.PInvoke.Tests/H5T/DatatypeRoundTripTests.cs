using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using static UnitTests.TestFile;

namespace UnitTests
{
    /// <summary>Verifies file byte order, conversion and native ownership of datatype metadata.</summary>
    [TestClass]
    [TestCategory("H5T")]
    public unsafe class DatatypeRoundTripTests
    {
        /// <summary>Reads independently specified bytes into wider native elements.</summary>
        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void ConvertEndian(bool big)
        {
            long source = big ? H5T.STD_I32BE : H5T.STD_I32LE;
            Assert.IsTrue(H5T.compiler_conv(source, H5T.NATIVE_DOUBLE) >= 0);
            byte[] bytes = new byte[16];
            byte[] input = big ? [0, 0, 1, 2, 255, 255, 255, 254] : [2, 1, 0, 0, 254, 255, 255, 255];
            input.CopyTo(bytes, 0);
#if HDF_LEGACY
            fixed (byte* p = bytes)
                Check(H5T.convert(source, H5T.NATIVE_DOUBLE, (IntPtr)2, (IntPtr)p, IntPtr.Zero));
#else
            Assert.ThrowsExactly<ArgumentException>(() => H5T.convert(source, H5T.NATIVE_DOUBLE, (IntPtr)2, bytes.AsSpan(0, 15)));
            Check(H5T.convert(source, H5T.NATIVE_DOUBLE, (IntPtr)2, bytes.AsSpan()));
#endif
            Assert.AreEqual(258d, BitConverter.ToDouble(bytes, 0));
            Assert.AreEqual(-2d, BitConverter.ToDouble(bytes, 8));

            fixed (byte* p = bytes)
                Check(H5T.convert(H5T.NATIVE_DOUBLE, H5T.NATIVE_FLOAT, (IntPtr)2, (IntPtr)p, IntPtr.Zero));
            Assert.AreEqual(258f, BitConverter.ToSingle(bytes, 0));
            Assert.AreEqual(-2f, BitConverter.ToSingle(bytes, 4));
        }

        /// <summary>Exercises nonstandard precision, byte order, sign and padding on a transient copy.</summary>
        [TestMethod]
        [DataRow(9, 3, true)]
        [DataRow(16, 8, false)]
        [DataRow(31, 1, false)]
        [DataRow(32, 0, true)]
        public void IntegerLayout(int bits, int offset, bool signed)
        {
            using var f = new TestFile();
            long type = f.Own(H5T.copy(H5T.STD_I32LE), H5T.close);
            var sign = signed ? H5T.sign_t.SGN_2 : H5T.sign_t.NONE;
            Check(H5T.set_order(type, H5T.order_t.BE));
            Check(H5T.set_precision(type, (IntPtr)bits));
            Check(H5T.set_offset(type, (IntPtr)offset));
            Check(H5T.set_sign(type, sign));
            Check(H5T.set_pad(type, H5T.pad_t.ONE, H5T.pad_t.ZERO));

            Assert.AreEqual(H5T.order_t.BE, H5T.get_order(type));
            Assert.AreEqual((IntPtr)bits, H5T.get_precision(type));
            Assert.AreEqual(offset, H5T.get_offset(type));
            Assert.AreEqual(sign, H5T.get_sign(type));
            H5T.pad_t low = default, high = default;
            Check(H5T.get_pad(type, ref low, ref high));
            Assert.AreEqual(H5T.pad_t.ONE, low);
            Assert.AreEqual(H5T.pad_t.ZERO, high);
            long native = f.Own(H5T.get_native_type(type, H5T.direction_t.DEFAULT), H5T.close);
            Assert.IsTrue(H5T.get_precision(native).ToInt64() >= bits);
            Assert.AreEqual(sign, H5T.get_sign(native));
        }

        /// <summary>Checks each floating-point field and the exponent bias.</summary>
        [TestMethod]
        [DataRow(32, 23, 8, 127)]
        [DataRow(64, 52, 11, 1023)]
        public void FloatingPointLayout(int width, int fraction, int exponent, int bias)
        {
            using var f = new TestFile();
            long type = f.Own(H5T.copy(width == 32 ? H5T.IEEE_F32BE : H5T.IEEE_F64BE), H5T.close);
            Check(H5T.set_fields(type, (IntPtr)(width - 1), (IntPtr)fraction, (IntPtr)exponent, IntPtr.Zero, (IntPtr)fraction));
            Check(H5T.set_ebias(type, (IntPtr)(bias - 1)));
            Check(H5T.set_norm(type, H5T.norm_t.IMPLIED));
            Check(H5T.set_inpad(type, H5T.pad_t.ONE));
            IntPtr sign = default, exp = default, expBits = default, mantissa = default, mantissaBits = default;
            Check(H5T.get_fields(type, ref sign, ref exp, ref expBits, ref mantissa, ref mantissaBits));
            Assert.AreEqual((IntPtr)(width - 1), sign);
            Assert.AreEqual((IntPtr)fraction, exp);
            Assert.AreEqual((IntPtr)exponent, expBits);
            Assert.AreEqual(IntPtr.Zero, mantissa);
            Assert.AreEqual((IntPtr)fraction, mantissaBits);
            Assert.AreEqual((IntPtr)(bias - 1), H5T.get_ebias(type));
            Assert.AreEqual(H5T.norm_t.IMPLIED, H5T.get_norm(type));
            Assert.AreEqual(H5T.pad_t.ONE, H5T.get_inpad(type));
        }

        /// <summary>Checks native pointers for enum names, values and base type ownership.</summary>
        [TestMethod]
        [DataRow(-42)]
        [DataRow(0)]
        [DataRow(16777217)]
        public void EnumValues(int value)
        {
            using var f = new TestFile();
            long type = f.Own(H5T.enum_create(H5T.NATIVE_INT), H5T.close);
            Check(H5T.enum_insert(type, "ready", (IntPtr)(&value)));
            int found = ~value;
            Check(H5T.enum_valueof(type, "ready", (IntPtr)(&found)));
            Assert.AreEqual(value, found);
            int member = ~value;
            Check(H5T.get_member_value(type, 0, (IntPtr)(&member)));
            Assert.AreEqual(value, member);
            var name = new StringBuilder(32);
            Check(H5T.enum_nameof(type, (IntPtr)(&found), name, (IntPtr)32));
            Assert.AreEqual("ready", name.ToString());
            long parent = f.Own(H5T.get_super(type), H5T.close);
            Assert.IsTrue(H5T.equal(parent, H5T.NATIVE_INT) > 0);
        }

        /// <summary>Checks array dimensions and independent ownership of the base datatype.</summary>
        [TestMethod]
        [DataRow(1)]
        [DataRow(2)]
        [DataRow(3)]
        public void ArrayShape(int rank)
        {
            using var f = new TestFile();
            ulong[] shape = Enumerable.Range(2, rank).Select(x => (ulong)x).ToArray();
            long type = f.Own(H5T.array_create(H5T.STD_I32BE, (uint)rank, shape), H5T.close);
            Assert.AreEqual(rank, H5T.get_array_ndims(type));
            var actual = new ulong[rank];
            Assert.AreEqual(rank, H5T.get_array_dims(type, actual));
            CollectionAssert.AreEqual(shape, actual);
            long parent = f.Own(H5T.get_super(type), H5T.close);
            Assert.IsTrue(H5T.equal(H5T.STD_I32BE, parent) > 0);
        }

        /// <summary>Represents a naturally aligned memory record with padding before the value.</summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct Sample
        {
            /// <summary>Identifies the source channel.</summary>
            public byte Channel;

            /// <summary>Contains the measured value.</summary>
            public double Value;
        }

        /// <summary>Checks padded memory, packed file records and projection by a UTF-8 member name.</summary>
        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void CompoundProjection(bool packed)
        {
            using var f = new TestFile();
            long memory = f.Own(H5T.create(H5T.class_t.COMPOUND, (IntPtr)sizeof(Sample)), H5T.close);
            IntPtr offset = Marshal.OffsetOf<Sample>(nameof(Sample.Value));
            Check(H5T.insert(memory, "channel", IntPtr.Zero, H5T.NATIVE_UCHAR));
            Check(H5T.insert(memory, "温度", offset, H5T.NATIVE_DOUBLE));
            long type = f.Own(H5T.copy(memory), H5T.close);
            if (packed) Check(H5T.pack(type));
            Check(H5T.commit(f.Id, "Sample", type));
            Check(H5T.flush(type));
            long dataset = f.Create(type, f.Space(2));
            Sample* samples = stackalloc Sample[] { new() { Channel = 3, Value = -2.25 }, new() { Channel = 5, Value = 9.5 } };
            Check(H5D.write(dataset, memory, 0, 0, 0, (IntPtr)samples));

            f.Reopen();
            type = f.Own(H5T.open(f.Id, "Sample"), H5T.close);
            Check(H5T.H5Trefresh(type));
            Check(H5T.refresh(type));
            Assert.IsTrue(H5T.committed(type) > 0);
            f.Own(H5T.get_create_plist(type), H5P.close);
            Assert.IsTrue(H5T.detect_class(type, H5T.class_t.FLOAT) > 0);
            Assert.AreEqual(2, H5T.get_nmembers(type));
            Assert.AreEqual(1, H5T.get_member_index(type, "温度"));
            Assert.AreEqual(packed ? (IntPtr)1 : offset, H5T.get_member_offset(type, 1));
            Assert.AreEqual(H5T.class_t.FLOAT, H5T.get_member_class(type, 1));
            long field = f.Own(H5T.get_member_type(type, 1), H5T.close);
            Assert.IsTrue(H5T.equal(field, H5T.NATIVE_DOUBLE) > 0);
            IntPtr name = H5T.get_member_name(type, 1);
            Assert.AreNotEqual(IntPtr.Zero, name);
            try
            {
                var bytes = Encoding.UTF8.GetBytes("温度\0");
                for (int i = 0; i < bytes.Length; i++) Assert.AreEqual(bytes[i], Marshal.ReadByte(name, i));
            }
            finally { Check(H5.free_memory(name)); }

            long projection = f.Own(H5T.create(H5T.class_t.COMPOUND, (IntPtr)8), H5T.close);
            Check(H5T.insert(projection, "温度", IntPtr.Zero, H5T.NATIVE_DOUBLE));
            double* output = stackalloc double[2];
            Check(H5D.read(f.Open(), projection, 0, 0, 0, (IntPtr)output));
            Assert.AreEqual(-2.25, output[0]);
            Assert.AreEqual(9.5, output[1]);
        }
    }
}
