using System;
using System.IO;
using PilotTestingTools.Shared;

namespace PilotUITesting.Client
{
    /// <summary>
    /// Сохранённый вход клиента Pilot, по которому <see cref="PilotApp.StartOrAttach"/> входит в базу без окна логина.
    /// Пароль шифруется методом самого клиента (открытый пароль в настройках клиент не принимает). То же делает pilottest --login.
    /// </summary>
    public static class PilotClientLogin
    {
        /// <summary>
        /// Записать вход в настройки клиента из конфигурации (exe, клиент, сервер - serverUrl) под текущим пользователем Windows.
        /// Клиент должен быть закрыт (при выходе он перезаписывает настройки) и хотя бы раз запускаться (файл настроек уже есть).
        /// </summary>
        public static void Save(PilotUiConfig config, string user, string password)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }
            ClientLoginFile.Save(config.ResolvedExePath, config.ProductFolder, config.ServerUrl, user, password);
            PilotLog.Action($"сохранён вход клиента {config.ProductFolder}: {user} в {config.ServerUrl}");
        }

        /// <summary>Файл настроек клиента, в котором хранится сохранённый вход (для копии и возврата после тестов).</summary>
        public static string SettingsPath(PilotUiConfig config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }
            return ClientLoginFile.SettingsPath(config.ProductFolder);
        }

        internal static void RequireNoPendingRestore(string settingsPath)
        {
            if (File.Exists(BackupPath(settingsPath)))
            {
                throw new InvalidOperationException(RestoreInstructions(settingsPath));
            }
        }

        internal static void Backup(string settingsPath)
        {
            CopySettings(settingsPath, BackupPath(settingsPath), replace: false);
        }

        internal static void RestoreBackup(string settingsPath, Func<bool> isClientRunning)
        {
            if (isClientRunning())
            {
                throw new InvalidOperationException("Клиент Pilot не закрылся. " + RestoreInstructions(settingsPath));
            }

            string backupPath = BackupPath(settingsPath);
            CopySettings(backupPath, settingsPath, replace: true);
            File.Delete(backupPath);
        }

        private static string BackupPath(string settingsPath) => settingsPath + ".pilot-ui-tests.bak";

        private static string RestoreInstructions(string settingsPath)
        {
            return $"Сохранена резервная копия входа Pilot: «{BackupPath(settingsPath)}». "
                + $"После закрытия клиента скопируйте её в «{settingsPath}» с заменой и удалите резервную копию.";
        }

        private static void CopySettings(string source, string destination, bool replace)
        {
            string staged = destination + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.Copy(source, staged);
                if (replace && File.Exists(destination))
                {
                    File.Replace(staged, destination, null);
                }
                else
                {
                    File.Move(staged, destination);
                }
            }
            finally
            {
                File.Delete(staged);
            }
        }
    }
}
