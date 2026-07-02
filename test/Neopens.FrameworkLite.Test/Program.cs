using Neopens.FrameworkLite.Core;
using Neopens.FrameworkLite.Logging;
using Neopens.FrameworkLite.Test;
using System.Reflection;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;




const string TestService = nameof(TestService);

ServiceManager.Instance.Initialize(null);

ServiceManager.Instance.Register("Neopens.FrameworkLite.Test.dll", "TestService01");
ServiceManager.Instance.Register("Neopens.FrameworkLite.Test.dll", TestService);


Console.ReadLine( );

//Console.WriteLine("Hello, World!");
