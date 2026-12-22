using Invokable.Configuration;
using Invokable.Configuration.Dialogs;
using Invokable.WebService.UI.Builder;
using Invokable.WebService.UI.Descriptors;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace Invokable.Trigger.Abstractions.Test.Configuration.Dialogs;

public class OptionsDialogMechanicsTests
{
    [Test]
    public void BuildFields_resolves_the_keys_of_the_expressions()
    {
        var dialog = new TestTriggerDialog();

        var fields = dialog.BuildFields(string.Empty);

        Assert.That(fields.Select(field => field.Key), Is.EqualTo(new[] { "value" }));
    }

    [Test]
    public void BuildFields_prefixes_the_keys_with_the_entry_path()
    {
        var dialog = new TestTriggerDialog();

        var fields = dialog.BuildFields("triggers[0]");

        Assert.That(fields.Select(field => field.Key), Is.EqualTo(new[] { "triggers[0].value" }));
    }

    [Test]
    public void LoadEntry_deserializes_the_configuration()
    {
        var dialog = new TestTriggerDialog();

        var options = dialog.LoadEntry("""{"value":5}""");

        Assert.That(options, Is.InstanceOf<TestTriggerOptions>());
        Assert.That(((TestTriggerOptions)options!).Value, Is.EqualTo(5));
    }

    [Test]
    public void LoadEntry_falls_back_to_the_defaults()
    {
        var dialog = new TestTriggerDialog();

        var withoutConfig = dialog.LoadEntry(null);
        var withBrokenConfig = dialog.LoadEntry("not json");

        Assert.That(((TestTriggerOptions)withoutConfig!).Value, Is.EqualTo(1));
        Assert.That(((TestTriggerOptions)withBrokenConfig!).Value, Is.EqualTo(1));
    }

    [Test]
    public void SubmitEntry_serializes_the_options_back_to_the_configuration()
    {
        var dialog = new TestTriggerDialog();
        var fields = new JsonObject { ["value"] = 7 };

        var submission = dialog.SubmitEntry("triggers[0]", fields);

        Assert.That(submission.ConfigJson, Is.Not.Null);
        Assert.That(submission.ConfigJson, Does.Contain("7"));
        Assert.That(submission.FieldErrors, Is.Null);
    }

    [Test]
    public void SubmitEntry_prefixes_the_validation_errors()
    {
        var dialog = new TestTriggerDialog();
        var fields = new JsonObject { ["value"] = 0 };

        var submission = dialog.SubmitEntry("triggers[2]", fields);

        Assert.That(submission.ConfigJson, Is.Null);
        Assert.That(submission.FieldErrors!["triggers[2].value"], Does.Contain("at least 1"));
    }

    [Test]
    public void SubmitEntry_reports_an_unreadable_configuration_at_the_entry_path()
    {
        var dialog = new TestTriggerDialog();
        var fields = new JsonObject { ["value"] = "not a number" };

        var submission = dialog.SubmitEntry("triggers[1]", fields);

        Assert.That(submission.ConfigJson, Is.Null);
        Assert.That(submission.FieldErrors!.ContainsKey("triggers[1]"), Is.True);
    }

    [Test]
    public void The_dialog_declares_its_trigger_type_and_options_type()
    {
        var dialog = new TestTriggerDialog();

        Assert.That(dialog.TriggerType, Is.EqualTo(typeof(TestTrigger)));
        Assert.That(dialog.OptionsType, Is.EqualTo(typeof(TestTriggerOptions)));
        Assert.That(dialog.Describe(new TestTriggerOptions(4)), Is.EqualTo("Test — 4"));
        Assert.That(dialog.CreateDefault(), Is.InstanceOf<TestTriggerOptions>());
    }
}
