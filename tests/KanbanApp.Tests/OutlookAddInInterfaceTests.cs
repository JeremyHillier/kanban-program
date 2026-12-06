using System;
using KanbanOutlookAddIn;

namespace KanbanApp.Tests;

// Outlook finds the add-in's start-up calls and its ribbon by these interface ids. A wrong id fails without a word:
// Outlook loads the add-in and shows no button. The ids are Office's own, read from its type libraries (MSADDNDR.OLB
// and MSO.DLL); src/KanbanOutlookAddIn/ComInterfaces.cs is compiled into these tests.
public sealed class OutlookAddInInterfaceTests
{
    [Fact]
    public void TheRibbonInterface_HasOfficesId() =>
        Assert.Equal(new Guid("000C0396-0000-0000-C000-000000000046"), typeof(IRibbonExtensibility).GUID);

    [Fact]
    public void TheStartUpInterface_HasOfficesId() =>
        Assert.Equal(new Guid("B65AD801-ABAF-11D0-BB8B-00A0C90F2744"), typeof(IDTExtensibility2).GUID);
}
