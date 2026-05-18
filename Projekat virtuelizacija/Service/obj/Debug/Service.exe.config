<?xml version="1.0" encoding="utf-8" ?>
<configuration>
	<startup>
		<supportedRuntime version="v4.0" sku=".NETFramework,Version=v4.8" />
	</startup>

	<appSettings>
		<add key="V_threshold" value="10" />
		<add key="I_threshold" value="5" />
		<add key="AverageDeviationPercent" value="25" />
		<add key="ServerStoragePath" value="..\..\..\ServerStorage" />
	</appSettings>

	<system.serviceModel>
		<bindings>
			<netTcpBinding>
				<binding name="SmartGridTcpBinding"
						 transferMode="Streamed"
						 maxReceivedMessageSize="10485760"
						 openTimeout="00:01:00"
						 closeTimeout="00:01:00"
						 sendTimeout="00:05:00"
						 receiveTimeout="00:10:00">
					<security mode="None" />
				</binding>
			</netTcpBinding>
		</bindings>

		<services>
			<service name="Service.SmartGridService">
				<host>
					<baseAddresses>
						<add baseAddress="net.tcp://localhost:4007" />
					</baseAddresses>
				</host>

				<endpoint address="SmartGridService"
						  binding="netTcpBinding"
						  bindingConfiguration="SmartGridTcpBinding"
						  contract="Common.ISmartGridService" />
			</service>
		</services>
	</system.serviceModel>
</configuration>