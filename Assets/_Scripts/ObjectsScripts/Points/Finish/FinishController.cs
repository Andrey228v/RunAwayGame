using Assets._Scripts.SaveLoad.Data.Interfaces;
using Assets.Scripts.SaveLoad.Data;
using System;

namespace Assets._Scripts.ObjectsScripts.Points.Finish
{
    public sealed class FinishController : IFinish, IDisposable
    {
        private readonly FinishPointView _finishPointView;
        private readonly FinishModel _finishModel;

        public FinishController(FinishModel finishModel, FinishPointView finishPointView)
        {
            _finishModel = finishModel ?? throw new ArgumentNullException(nameof(finishModel));
            _finishPointView = finishPointView ?? throw new ArgumentNullException(nameof(finishPointView));

            _finishPointView.OnActivateObject += SetActivateStatus;
            _finishModel.OnObjectStatusChange += UpdatePointView;
        }

        public void Dispose()
        {
            _finishPointView.OnActivateObject -= SetActivateStatus;
            _finishModel.OnObjectStatusChange -= UpdatePointView;
        }

        public void Finish(LevelData levelData)
        {
            _finishModel.Reset();
        }

        public void SetActivateStatus(bool status)
        {
            _finishModel.SetActivateStatus(status);
        }

        public void UpdatePointView(bool isActivated)
        {
            _finishPointView.UpdateView(isActivated);
        }
    }
}
