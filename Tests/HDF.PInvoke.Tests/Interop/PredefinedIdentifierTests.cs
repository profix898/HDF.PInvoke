using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using HDF.PInvoke;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace UnitTests
{
    /// <summary>Validates predefined identifiers against the loaded library's own metadata.</summary>
    [TestClass]
    [TestCategory("Interop")]
    public class PredefinedIdentifierTests
    {
        /// <summary>Every exported error message must be distinct, resolvable and readable.</summary>
        [TestMethod]
        public void ErrorIdentifiersResolveToMessages()
        {
            Assert.AreEqual(H5I.type_t.ERROR_CLASS, H5I.get_type(H5E.ERR_CLS));
            var ids = new HashSet<long>();
            var text = new StringBuilder(512);
            foreach (var property in typeof(H5E).GetProperties(BindingFlags.Public | BindingFlags.Static))
            {
                if (property.PropertyType != typeof(long) || property.Name == nameof(H5E.ERR_CLS)) continue;

                long id = (long)property.GetValue(null);
                Assert.AreEqual(H5I.type_t.ERROR_MSG, H5I.get_type(id), property.Name);
                Assert.IsTrue(ids.Add(id), property.Name);

                text.Clear();
                var kind = (H5E.type_t)(-1);
                var length = H5E.get_msg(id, ref kind, text, (IntPtr)text.Capacity);
                Assert.IsTrue(kind is H5E.type_t.MAJOR or H5E.type_t.MINOR, property.Name);
                Assert.IsTrue(length.ToInt64() > 0, property.Name);
                Assert.AreEqual(length.ToInt64(), (long)Encoding.UTF8.GetByteCount(text.ToString()), property.Name);
            }
        }

        /// <summary>Standard and architecture-specific names must select identical on-disk representations.</summary>
        [TestMethod]
        [DataRow("I", H5T.class_t.INTEGER)]
        [DataRow("U", H5T.class_t.INTEGER)]
        [DataRow("B", H5T.class_t.BITFIELD)]
        [DataRow("F", H5T.class_t.FLOAT)]
        public void PortableTypesMatchAliases(string code, H5T.class_t kind)
        {
            static long Id(string name)
            {
                var property = typeof(H5T).GetProperty(name);
                Assert.IsNotNull(property, name);
                return (long)property.GetValue(null);
            }

            foreach (int bits in new[] { 8, 16, 32, 64 })
            {
                if (code == "F" && bits < 32) continue;

                string suffix = code + bits;
                string prefix = code == "F" ? "IEEE_" : "STD_";
                foreach (var order in new[] { H5T.order_t.LE, H5T.order_t.BE })
                {
                    string name = prefix + suffix + order;
                    long id = Id(name);
                    Assert.AreEqual(kind, H5T.get_class(id), name);
                    Assert.AreEqual((IntPtr)(bits / 8), H5T.get_size(id), name);
                    Assert.AreEqual(order, H5T.get_order(id), name);
                    if (kind == H5T.class_t.INTEGER)
                    {
                        Assert.AreEqual(code == "I" ? H5T.sign_t.SGN_2 : H5T.sign_t.NONE, H5T.get_sign(id), name);
                    }

                    if (order == H5T.order_t.LE)
                    {
                        Assert.AreEqual(id, Id("INTEL_" + suffix), name);
                        Assert.AreEqual(id, Id("ALPHA_" + suffix), name);
                    }
                    else
                    {
                        Assert.AreEqual(id, Id("MIPS_" + suffix), name);
                    }
                }
            }
        }
    }
}
