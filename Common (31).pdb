<?xml version="1.0" encoding="utf-8" ?>
<configuration>
	<startup>
		<supportedRuntime version="v4.0" sku=".NETFramework,Version=v4.8" />
	</startup>

	<appSettings>
		<add key="DatasetPath" value="..\..\..\Data\smart_grid_dataset.csv" />
		<add key="RejectsLogPath" value="..\..\..\Logs\client_rejects.csv" />
		<add key="DisposeTestLogPath" value="..\..\..\Logs\dispose_test.csv" />
		<add key="ServiceFaultLogPath" value="..\..\..\Logs\service_faults.csv" />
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

		<client>
			<endpoint name="SmartGridService"
					  address="net.tcp://localhost:4007/SmartGridService"
					  binding="netTcpBinding"
					  bindingConfiguration="SmartGridTcpBinding"
					  contract="Common.ISmartGridService" />
		</client>
	</system.serviceModel>
</configuration>