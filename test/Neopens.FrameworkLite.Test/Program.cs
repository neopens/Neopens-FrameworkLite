using Neopens.FrameworkLite.Core;
using Neopens.FrameworkLite.Logging;
using Neopens.FrameworkLite.Test;
using Neopens.FrameworkLite.Test.BusinessServices;
using System.Reflection;
using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;



const string serviceName = nameof(ConsoleService);

ServiceManager.Instance.Initialize(null);

ServiceManager.Instance.Register("Neopens.FrameworkLite.Test.dll", serviceName);

//ServiceManager.Instance.Register<ConsoleService>();

var result = ServiceManager.Instance.SendMessage(serviceName, "Handle2");


Console.ReadLine();



//Console.WriteLine("Hello, World!");
