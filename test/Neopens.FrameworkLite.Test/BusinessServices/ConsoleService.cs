using Neopens.FrameworkLite.Core;
using Neopens.FrameworkLite.Logging;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;

namespace Neopens.FrameworkLite.Test.BusinessServices
{
    internal class ConsoleService : BusinessService
    {
        private readonly ConsoleController _controller;

        /*
        protected ConsoleService(ConsoleController controller)
        {
            _controller = controller;
        }
        */

        public void Handle()
        {
            _controller.Do();
        }
    }
    class ConsoleController
    {
        private readonly ConsoleHandler _handler;

        public ConsoleController(ConsoleHandler handler)
        {
            this._handler = handler;
        }

        public ConsoleController()
        {
            
        }

        public void Do()
        {
            _handler.Handle();
        }
    }

    class ConsoleHandler
    {
        public ConsoleHandler()
        {

        }

        public void Handle() 
        {
            LoggerFactory.Default.Warn($"{this.GetType().Name} Handle .....");

           // Debug.WriteLine($"{this.GetType().Name} Handle .....");
        }
    }

}
