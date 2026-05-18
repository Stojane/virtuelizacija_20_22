using System;
using System.ServiceModel;

namespace Service
{
    class Program
    {
        static void Main(string[] args)
        {
            using (ServiceHost host = new ServiceHost(typeof(SmartGridService)))
            {
                host.Open();

                Console.WriteLine("Smart Grid WCF servis je pokrenut.");
                Console.WriteLine("Adresa: net.tcp://localhost:4007/SmartGridService");
                Console.WriteLine("Pritisni ENTER za gasenje servisa.");
                Console.ReadLine();
            }
        }
    }
}