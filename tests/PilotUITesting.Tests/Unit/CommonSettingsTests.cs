using System;
using System.Collections.Generic;
using System.Runtime.Remoting.Messaging;
using System.Runtime.Remoting.Proxies;
using Ascon.Pilot.DataClasses;
using Ascon.Pilot.Server.Api;
using Ascon.Pilot.Server.Api.Contracts;
using NUnit.Framework;
using PilotUITesting.Data;

namespace PilotUITesting.Tests.Unit
{
    [TestFixture]
    [NonParallelizable]
    public class CommonSettingsTests
    {
        private const string Key = "test.setting";
        private const int OrgUnit = 42;
        private const string Requested = "fake-requested-value";
        private const string Stored = "fake-stored-value";

        [TestCase(Requested, Requested, "запись", true)]
        [TestCase(null, null, "удаление", true)]
        [TestCase(Requested, Stored, "запись", false)]
        [TestCase(null, Stored, "удаление", false)]
        public void Common_setting_values_do_not_appear_in_diagnostics(string requested, string stored, string operation, bool applied)
        {
            SettingsApi server = new SettingsApi(stored);
            using (PilotServerClient client = new PilotServerClient((IServerApi)server.GetTransparentProxy()))
            {
                List<string> log = new List<string>();
                Action<string> originalSink = PilotLog.Sink;
                PilotLog.Sink = log.Add;
                try
                {
                    TestDelegate set = () => client.SetCommonSetting(Key, requested, OrgUnit, TimeSpan.Zero);
                    if (applied)
                    {
                        Assert.That(set, Throws.Nothing);
                    }
                    else
                    {
                        InvalidOperationException error = Assert.Throws<InvalidOperationException>(set);
                        Assert.That(error.Message, Does.Contain(Key).And.Contain(OrgUnit.ToString()).And.Contain(operation)
                            .And.Not.Contain(Requested).And.Not.Contain(Stored));
                    }

                    Assert.That(server.Change.Value, Is.EqualTo(requested));
                    Assert.That(server.Change.Key, Is.EqualTo(Key));
                    Assert.That(server.Change.OrgUnitId, Is.EqualTo(OrgUnit));
                    Assert.That(log, Has.Count.EqualTo(1));
                    Assert.That(log[0], Does.Contain(Key).And.Contain(OrgUnit.ToString()).And.Contain(operation)
                        .And.Not.Contain(Requested).And.Not.Contain(Stored));
                }
                finally
                {
                    PilotLog.Sink = originalSink;
                }
            }
        }

        private sealed class SettingsApi : RealProxy
        {
            private readonly DSettings _settings;

            internal SettingsApi(string stored) : base(typeof(IServerApi))
            {
                DSettingsCollection collection = new DSettingsCollection();
                if (stored != null)
                {
                    collection.Values.Add(Key, stored);
                }
                _settings = new DSettings();
                _settings.CommonSettings.Add(OrgUnit, collection);
            }

            internal DSettingsChange Change { get; private set; }

            public override IMessage Invoke(IMessage message)
            {
                IMethodCallMessage call = (IMethodCallMessage)message;
                switch (call.MethodName)
                {
                    case nameof(IServerApi.ChangeSettings):
                        Change = (DSettingsChange)call.Args[0];
                        return new ReturnMessage(null, null, 0, call.LogicalCallContext, call);
                    case nameof(IServerApi.GetCommonSettings):
                        return new ReturnMessage(_settings, null, 0, call.LogicalCallContext, call);
                    default:
                        throw new NotSupportedException(call.MethodName);
                }
            }
        }
    }
}
