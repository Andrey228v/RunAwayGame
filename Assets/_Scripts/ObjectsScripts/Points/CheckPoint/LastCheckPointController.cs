using Assets._Scripts.SaveLoad.Data;
using Assets._Scripts.SaveLoad.Data.Interfaces;
using Assets.Scripts.SaveLoad.Data;
using UnityEngine;

namespace Assets._Scripts.ObjectsScripts.Points.CheckPoint
{
    public sealed class LastCheckPointController : ISave, ILoad, IDieRestart, IFinish, IReset
    {
        private readonly LastCheckPointModel _model;
        private readonly Pose _start;

        public LastCheckPointController(LastCheckPointModel model, Pose start)
        {
            _model = model;
            _start = start;
        }

        public void Load(LevelData levelData)
        {
            if (!levelData.HasActiveCheckpoint())
            {
                levelData.LastCheckPointPosition = CreateStart();
            }

            _model.SetTransorm(levelData.LastCheckPointPosition);
        }

        public void SetData(Vector3 coords)
        {
            _model.SetTransorm(new LastCheckPointData { position = coords, rotation = _start.rotation });
        }

        public void Finish(LevelData levelData)
        {
            _model.SetTransorm(CreateStart());
            Save(levelData);
        }

        public void DieRestart(LevelData levelData)
        {
            _model.SetTransorm(levelData.LastCheckPointPosition);
        }

        public void ResetAllObjects(LevelConfig levelConfig)
        {
            _model.SetTransorm(CreateStart());
        }

        public void Save(LevelData levelData)
        {
            levelData.LastCheckPointPosition = _model.Position;
        }

        private LastCheckPointData CreateStart()
        {
            return new LastCheckPointData { position = _start.position, rotation = _start.rotation };
        }
    }
}
