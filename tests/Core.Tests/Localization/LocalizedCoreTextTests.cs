using System.Globalization;
using Otools.Net.StartAsAdmin.Core.Dashboard;
using Otools.Net.StartAsAdmin.Core.ManagedTasks;
using Otools.Net.StartAsAdmin.Core.Models;
using Otools.Net.StartAsAdmin.Core.Validation;

namespace Otools.Net.StartAsAdmin.Core.Tests.Localization;

/// <summary>Core texts follow the UI language; the audit text for the event log stays English.</summary>
public sealed class LocalizedCoreTextTests
{
    [Fact]
    public void DurationFormatter_InRussian_UsesRussianUnits() =>
        InLanguage("ru", () =>
        {
            Assert.Equal("850 мс", DurationFormatter.Format(TimeSpan.FromMilliseconds(850)));
            Assert.Equal("1 мин 5 с", DurationFormatter.Format(TimeSpan.FromSeconds(65)));
        });

    [Fact]
    public void Validator_InSpanish_ReturnsSpanishMessages() =>
        InLanguage("es", () =>
        {
            var errors = ManagedTaskValidator.Validate(new ManagedTask { Name = " ", ExecutablePath = @"C:\Tools\tool.exe" });

            Assert.Contains("Escriba un nombre para la tarea.", errors);
        });

    [Fact]
    public void AccountDisplay_FollowsTheUiLanguage() =>
        InLanguage("ru", () =>
            Assert.Equal("Вошедший пользователь", new ManagedTask { Name = "x", ExecutablePath = "x", RunAs = RunAsAccount.CurrentUser }.AccountDisplay));

    [Fact]
    public void TaskChanges_StaysEnglish_WhateverTheUiLanguage() =>
        InLanguage("ru", () =>
        {
            var task = new ManagedTask { Name = "Tool", ExecutablePath = @"C:\Tools\tool.exe", RunAs = RunAsAccount.CurrentUser };

            Assert.Equal("New task: \"C:\\Tools\\tool.exe\" as signed-in user (elevated), service.", TaskChanges.Describe(null, task));
        });

    private static void InLanguage(string language, Action test)
    {
        var previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
        try
        {
            test();
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }
}
