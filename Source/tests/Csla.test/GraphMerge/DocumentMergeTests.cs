//-----------------------------------------------------------------------
// <copyright file="DocumentMergeTests.cs" company="Marimer LLC">
//     Copyright (c) Marimer LLC. All rights reserved.
//     Website: https://cslanet.com
// </copyright>
// <summary>Tests merging the items of a business document</summary>
//-----------------------------------------------------------------------

using Csla.Core;
using Csla.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Csla.Test.GraphMerge
{
  [TestClass]
  public class DocumentMergeTests
  {
    private static CslaTestHost _testHost;

    [ClassInitialize]
    public static void ClassInitialize(TestContext context)
    {
      _testHost = CslaTestHost.Create();
    }

    [ClassCleanup]
    public static void ClassCleanup()
    {
      _testHost?.Dispose();
    }

    [TestMethod]
    public void MergeGraph_MergesDocumentItems()
    {
      var (target, source) = CreateTargetAndSource();

      new GraphMerger(_testHost.ApplicationContext).MergeGraph(target, source);

      AssertMerged(target, source);
    }

    [TestMethod]
    public async Task MergeGraphAsync_MergesDocumentItems()
    {
      var (target, source) = CreateTargetAndSource();

      await new GraphMerger(_testHost.ApplicationContext).MergeGraphAsync(target, source);

      AssertMerged(target, source);
    }

    [TestMethod]
    public void MergeGraph_MergesItemsOfChildDocument()
    {
      var targetParent = _testHost.GetDataPortal<MergeDocumentParent>().Create();
      FillTarget(targetParent.Document);
      targetParent.MockUpdated();
      var sourceParent = targetParent.Clone();
      ChangeSource(sourceParent.Document);

      new GraphMerger(_testHost.ApplicationContext).MergeGraph(targetParent, sourceParent);

      AssertMerged(targetParent.Document, sourceParent.Document);
    }

    [TestMethod]
    public async Task SaveAndMergeAsync_MergesSavedDocumentItems()
    {
      var document = await _testHost.GetDataPortal<SavedDocument>().FetchAsync();
      var kept = document[0];
      document.RemoveAt(1);
      var added = await document.AddNewAsync();
      added.Name = "c";

      await document.SaveAndMergeAsync();

      Assert.IsFalse(document.IsDirty, "IsDirty");
      Assert.AreEqual(0, document.DeletedCount, "DeletedCount");
      Assert.AreEqual(2, document.Count, "Count");
      Assert.IsTrue(ReferenceEquals(kept, document[0]), "kept item ref");
      Assert.IsTrue(ReferenceEquals(added, document[1]), "added item ref");
      Assert.IsFalse(added.IsNew, "added item IsNew");
      Assert.AreNotEqual(0, added.Id, "added item Id, set by its insert");
    }

    private static (MergeDocument Target, MergeDocument Source) CreateTargetAndSource()
    {
      var target = _testHost.GetDataPortal<MergeDocument>().Create();
      FillTarget(target);
      target.MockUpdated();

      var source = target.Clone();
      ChangeSource(source);

      return (target, source);
    }

    private static void FillTarget(MergeDocument target)
    {
      target.Title = "a";
      target.AddNew().Name = "1";
      target.AddNew().Name = "12";
    }

    private static void ChangeSource(MergeDocument source)
    {
      source.Title = "b";
      source[0].Name = "2";
      source.RemoveAt(1);
      source.AddNew().Name = "42";
      source.MockUpdated();
    }

    private static void AssertMerged(MergeDocument target, MergeDocument source)
    {
      Assert.AreEqual("b", target.Title, "Title");
      Assert.AreEqual(2, target.Count, "Count");
      Assert.AreEqual("2", target[0].Name, "[0] name");
      Assert.AreEqual("42", target[1].Name, "[1] name");
      Assert.IsFalse(ReferenceEquals(target[0], source[0]), "[0] ref");
      Assert.IsTrue(ReferenceEquals(target[1], source[1]), "[1] ref");
      Assert.AreEqual(0, target.DeletedCount, "DeletedCount");
      Assert.IsFalse(target.IsDirty, "IsDirty");
    }
  }

  [Serializable]
  public class MergeItem : BusinessBase<MergeItem>
  {
    public static readonly PropertyInfo<string> NameProperty = RegisterProperty<string>(c => c.Name);
    public string Name
    {
      get => GetProperty(NameProperty);
      set => SetProperty(NameProperty, value);
    }

    public void MockUpdated() => MarkOld();

    [CreateChild]
    private void CreateChild()
    { }
  }

  [Serializable]
  public class MergeDocument : BusinessDocumentBase<MergeDocument, MergeItem>
  {
    public static readonly PropertyInfo<string> TitleProperty = RegisterProperty<string>(nameof(Title));
    public string Title
    {
      get => GetProperty(TitleProperty);
      set => SetProperty(TitleProperty, value);
    }

    public int DeletedCount => DeletedList.Count;

    public void MockUpdated()
    {
      MarkOld();
      foreach (var item in this)
        item.MockUpdated();
      DeletedList.Clear();
    }

    [Create]
    [CreateChild]
    private void Create()
    { }
  }

  [Serializable]
  public class MergeDocumentParent : BusinessBase<MergeDocumentParent>
  {
    public static readonly PropertyInfo<MergeDocument> DocumentProperty = RegisterProperty<MergeDocument>(nameof(Document));
    public MergeDocument Document
    {
      get => GetProperty(DocumentProperty);
      private set => LoadProperty(DocumentProperty, value);
    }

    public void MockUpdated()
    {
      MarkOld();
      Document.MockUpdated();
    }

    [Create]
    private void Create([Inject] IChildDataPortal<MergeDocument> documentPortal)
    {
      Document = documentPortal.CreateChild();
    }
  }

  [Serializable]
  public class SavedDocument : BusinessDocumentBase<SavedDocument, SavedLine>
  {
    public int DeletedCount => DeletedList.Count;

    [Fetch]
    private void Fetch([Inject] IChildDataPortal<SavedLine> linePortal)
    {
      using (LoadListMode)
      {
        Add(linePortal.FetchChild(1, "a"));
        Add(linePortal.FetchChild(2, "b"));
      }
    }

    [Update]
    private async Task Update()
    {
      await FieldManager.UpdateChildrenAsync();
      await Child_UpdateAsync();
    }
  }

  [Serializable]
  public class SavedLine : BusinessBase<SavedLine>
  {
    private static int _lastId = 100;

    public static readonly PropertyInfo<int> IdProperty = RegisterProperty<int>(nameof(Id));
    public int Id
    {
      get => GetProperty(IdProperty);
      private set => LoadProperty(IdProperty, value);
    }

    public static readonly PropertyInfo<string> NameProperty = RegisterProperty<string>(nameof(Name));
    public string Name
    {
      get => GetProperty(NameProperty);
      set => SetProperty(NameProperty, value);
    }

    [CreateChild]
    private void Create()
    { }

    [FetchChild]
    private void Fetch(int id, string name)
    {
      Id = id;
      LoadProperty(NameProperty, name);
    }

    [InsertChild]
    private void Insert()
    {
      Id = Interlocked.Increment(ref _lastId);
    }

    [UpdateChild]
    private void Update()
    { }

    [DeleteSelfChild]
    private void DeleteSelf()
    { }
  }
}
