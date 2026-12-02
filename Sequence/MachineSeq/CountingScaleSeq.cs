using GreatechApp.Core.Enums;
using GreatechApp.Core.Events;
using GreatechApp.Core.Modal;
using GreatechApp.Core.Variable;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace Sequence.MachineSeq
{
    public class CountingScaleSeq : BaseClass
    {
        #region Enum
        public enum ErrorCode
        {
            WrongOrientation, //0
            BatchNotMatch,//1
            BoxQtyNotMatch,//2
            ExceedTotalBatchQty,//3
            ExceedUpperLimit, //4
        }
        #endregion

        #region Variable
        private SN m_SeqNum;
        private SN[] m_SeqRsm = new SN[Total_RSM];
        private string m_FailType;
        private string m_ContType;
        #endregion

        #region Enum
        public enum SN
        {
            NONE = -2,
            EOS = -1,
            Begin,

            // Runnning Routine
            TriggerVis,
            TriggerCodeReader,
            WaitVisionResult,
            RetryVisionResult,
            WaitCodeReaderResult,
            EndLot,
            //Error Routine
            ErrorRoutine,
            WaitResumeError,
        }
        #endregion

        #region Constructor
        public CountingScaleSeq()
        {
            m_SeqNum = SN.EOS;
        }
        #endregion

        #region Thread
        public override void OnRunSeq(object sender, EventArgs args)
        {
            try
            {
                if (Monitor.TryEnter(m_SyncSN))
                {
                    switch (m_SeqNum)
                    {
                        #region Running Routine
                        case SN.Begin:
                            m_TmrDelay.Time_Out = 0.6f;
                            Publisher.GetEvent<DatalogEntity>().Publish(new DatalogEntity { MsgType = LogMsgType.Info, MsgText = "Sequence:" + m_SeqNum + ", " + "Next Sequence:" + SN.TriggerVis.ToString() });
                            m_SeqNum = SN.TriggerVis;
                            break;

                        case SN.TriggerVis:
                            if (m_TmrDelay.TimeOut())
                            {
                                m_TmrDelay.Time_Out = 0.1f;
                                Publisher.GetEvent<DatalogEntity>().Publish(new DatalogEntity { MsgType = LogMsgType.Info, MsgText = "Sequence:" + m_SeqNum + ", " + "Next Sequence:" + SN.WaitVisionResult.ToString() });
                                Publisher.GetEvent<MachineOperation>().Publish(new SequenceEvent() { TargetSeqName = SQID.TopVisionSeq, MachineOpr = MachineOperationType.ProcStart });
                                Global.VisInspectResult = resultstatus.PendingResult.ToString();
                                Publisher.GetEvent<TopVisionResultEvent>().Publish();
                                m_SeqNum = SN.WaitVisionResult;
                            }
                            break;

                        case SN.WaitVisionResult:
                            if (m_SeqFlag.ProcVisCont)
                            {
                                Publisher.GetEvent<DatalogEntity>().Publish(new DatalogEntity { MsgType = LogMsgType.Info, MsgText = "Sequence:" + m_SeqNum + ", " + "ProcVisCont:" + m_SeqFlag.ProcVisCont });
                                m_SeqFlag.ProcVisCont = false;

                                switch (m_ContType)
                                {
                                    case "ReTriggerVis":
                                        m_TmrDelay.Time_Out = 0.6f;
                                        Publisher.GetEvent<DatalogEntity>().Publish(new DatalogEntity { MsgType = LogMsgType.Info, MsgText = "Sequence:" + m_SeqNum + ", " + "Next Sequence:" + SN.TriggerVis.ToString() });
                                        m_SeqNum = SN.TriggerVis;
                                        break;

                                    case "TriggerCodeReader":
                                        m_TmrDelay.Time_Out = 0.6f;
                                        Publisher.GetEvent<DatalogEntity>().Publish(new DatalogEntity { MsgType = LogMsgType.Info, MsgText = "Sequence:" + m_SeqNum + ", " + "Next Sequence:" + SN.TriggerCodeReader.ToString() });
                                        m_SeqNum = SN.TriggerCodeReader;
                                        break;
                                }
                            }
                            else if (m_SeqFlag.ProcVisFail)
                            {
                                Publisher.GetEvent<DatalogEntity>().Publish(new DatalogEntity { MsgType = LogMsgType.Info, MsgText = "Sequence:" + m_SeqNum + ", " + "ProcVisFail:" + m_SeqFlag.ProcVisFail });
                                m_SeqFlag.ProcVisFail = false;

                                switch (m_FailType)
                                {
                                    case "WrongOrientation":
                                        Global.ErrorMsg = ErrorCode.WrongOrientation.ToString();
                                        RaiseError((int)ErrorCode.WrongOrientation);
                                        break;
                                    case "ExceedUpperLimit":
                                        Global.ErrorMsg = ErrorCode.ExceedUpperLimit.ToString();
                                        RaiseError((int)ErrorCode.ExceedUpperLimit);
                                        break;
                                }
                                m_SeqRsm[(int)RSM.Err] = SN.TriggerVis;
                                Publisher.GetEvent<DatalogEntity>().Publish(new DatalogEntity { MsgType = LogMsgType.Info, MsgText = "Sequence:" + m_SeqNum + ", " + "Fail Type:" + m_FailType + ", " + "Next Sequence:" + SN.ErrorRoutine.ToString() + ", " + "Resume Sequence:" + m_SeqRsm[(int)RSM.Err].ToString() });
                                m_SeqNum = SN.ErrorRoutine;
                            }
                            break;

                        case SN.TriggerCodeReader:
                            if (m_TmrDelay.TimeOut() && !Global.CodeReaderBusy)
                            {
                                Global.CodeReaderBusy = true;
                                Publisher.GetEvent<DatalogEntity>().Publish(new DatalogEntity { MsgType = LogMsgType.Info, MsgText = "Sequence:" + m_SeqNum + ", " + "Next Sequence:" + SN.WaitCodeReaderResult.ToString() });
                                Publisher.GetEvent<MachineOperation>().Publish(new SequenceEvent() { TargetSeqName = SQID.CodeReaderSeq, MachineOpr = MachineOperationType.ProcStart });
                                Global.CodeReaderResult = resultstatus.PendingResult.ToString();
                                Global.OverallResult = Global.CodeReaderResult;
                                Publisher.GetEvent<OnCodeReaderEndResultEvent>().Publish();
                                m_SeqNum = SN.WaitCodeReaderResult;
                            }
                            break;

                        case SN.WaitCodeReaderResult:
                            if (m_SeqFlag.ProcCodeReaderFail)
                            {
                                Publisher.GetEvent<DatalogEntity>().Publish(new DatalogEntity { MsgType = LogMsgType.Info, MsgText = "Sequence:" + m_SeqNum + ", " + "ProcCodeReaderFail:" + m_SeqFlag.ProcCodeReaderFail });
                                m_SeqFlag.ProcCodeReaderFail = false;

                                switch (m_FailType)
                                {
                                    case "BatchNotMatch":
                                        m_TmrDelay.Time_Out = 0.1f;
                                        Global.ErrorMsg = ErrorCode.BatchNotMatch.ToString();
                                        m_SeqRsm[(int)RSM.Err] = SN.TriggerCodeReader;
                                        RaiseVerificationError((int)ErrorCode.BatchNotMatch);
                                        break;

                                    case "BoxQtyNotMatch":
                                        m_TmrDelay.Time_Out = 0.6f;
                                        Global.ErrorMsg = ErrorCode.BoxQtyNotMatch.ToString();
                                        m_SeqRsm[(int)RSM.Err] = SN.TriggerVis;
                                        RaiseError((int)ErrorCode.BoxQtyNotMatch);
                                        break;

                                    case "ExceedTotalBatchQty":
                                        m_TmrDelay.Time_Out = 0.1f;
                                        Global.ErrorMsg = ErrorCode.ExceedTotalBatchQty.ToString();
                                        m_SeqRsm[(int)RSM.Err] = SN.TriggerCodeReader;
                                        RaiseVerificationError((int)ErrorCode.ExceedTotalBatchQty);
                                        break;
                                }
                                Publisher.GetEvent<DatalogEntity>().Publish(new DatalogEntity { MsgType = LogMsgType.Info, MsgText = "Sequence:" + m_SeqNum + ", " + "Fail Type:" + m_FailType + ", " + "Next Sequence:" + SN.ErrorRoutine.ToString() + ", " + "Resume Sequence:" + m_SeqRsm[(int)RSM.Err].ToString() });
                                m_SeqNum = SN.ErrorRoutine;
                                Global.CodeReaderBusy = false;
                            }
                            else if (m_SeqFlag.ProcCodeReaderCont)
                            {
                                m_TmrDelay.Time_Out = 0.6f;
                                Publisher.GetEvent<DatalogEntity>().Publish(new DatalogEntity { MsgType = LogMsgType.Info, MsgText = "Sequence:" + m_SeqNum + ", " + "ProcCodeReaderCont:" + m_SeqFlag.ProcCodeReaderCont + ", " + "Next Sequence:" + SN.TriggerVis.ToString() + ", " + "Current Box Count:" + Global.CurrentBoxCount });
                                m_SeqFlag.ProcCodeReaderCont = false;
                                m_SeqNum = SN.TriggerVis;
                                Global.CodeReaderBusy = false;
                            }
                            else if (m_SeqFlag.EndLotComp)
                            {
                                Publisher.GetEvent<DatalogEntity>().Publish(new DatalogEntity { MsgType = LogMsgType.Info, MsgText = "Sequence:" + m_SeqNum + ", " + "EndLotComp:" + m_SeqFlag.EndLotComp + ", " + "Next Sequence:" + SN.EndLot.ToString() });
                                m_SeqFlag.EndLotComp = false;
                                m_SeqNum = SN.EndLot;
                                Global.CodeReaderBusy = false;
                            }
                            // CodeReaderBusy = false;
                            break;
                        #endregion

                        #region End Lot
                        case SN.EndLot:
                            Publisher.GetEvent<DatalogEntity>().Publish(new DatalogEntity { MsgType = LogMsgType.Info, MsgText = "Sequence:" + m_SeqNum + ", " + "Next Sequence:" + SN.EOS.ToString() });
                            m_SeqNum = SN.EOS;
                            break;
                        #endregion

                        #region Error Routine
                        case SN.ErrorRoutine:
                            if (m_TmrDelay.TimeOut())
                            {
                                if (m_SeqFlag.ProcContErrRtn)
                                {
                                    m_TmrDelay.Time_Out = 0.1f;
                                    Publisher.GetEvent<DatalogEntity>().Publish(new DatalogEntity { MsgType = LogMsgType.Info, MsgText = "Sequence:" + m_SeqNum + ", " + "ProcContErrRtn:" + m_SeqFlag.ProcContErrRtn + ", " + "Next Sequence:" + SN.WaitResumeError.ToString() });
                                    m_SeqFlag.ProcContErrRtn = false;
                                    m_SeqNum = SN.WaitResumeError;
                                }
                                else if (m_SeqFlag.EndLotComp)
                                {
                                    Publisher.GetEvent<DatalogEntity>().Publish(new DatalogEntity { MsgType = LogMsgType.Info, MsgText = "Sequence:" + m_SeqNum + ", " + "EndLotComp:" + m_SeqFlag.EndLotComp + ", " + "Next Sequence:" + SN.EndLot.ToString() });
                                    m_SeqFlag.EndLotComp = false;
                                    m_SeqNum = SN.EndLot;
                                }
                            }
                            break;

                        case SN.WaitResumeError:
                            if (Global.MachineStatus == MachineStateType.Running)
                            {
                                m_TmrDelay.Time_Out = 0.1f;
                                Publisher.GetEvent<DatalogEntity>().Publish(new DatalogEntity { MsgType = LogMsgType.Info, MsgText = "Sequence:" + m_SeqNum + ", " + "Next Sequence:" + m_SeqRsm[(int)RSM.Err].ToString() });
                                m_SeqNum = m_SeqRsm[(int)RSM.Err];
                                m_SeqRsm[(int)RSM.Err] = SN.NONE;
                            }
                            break;
                            #endregion
                    }
                }
            }
            catch (Exception ex)
            {
                string excepMsg = GenerateExceptionMsg(ex).ToString();
                Publisher.GetEvent<DatalogEntity>().Publish(new DatalogEntity() { MsgType = LogMsgType.Error, MsgText = $"{this.SeqName} {GetStringTableValue("Error")} : {excepMsg}" });
                Application.Current.Dispatcher.Invoke(() =>
                {
                    MessageBox.Show($"{GetStringTableValue("Sequence")}: {this.SeqName} {GetStringTableValue("EncounterCriticalError")}...\n {GetStringTableValue("Error")}: \n {excepMsg} \n", GetStringTableValue("Error"), MessageBoxButton.OK, MessageBoxImage.Error);
                });
                m_SeqNum = SN.EOS;
            }
        }
        #endregion

        #region Events
        protected override void InitializeData()
        {
            base.InitializeData();
        }

        public override void SubscribeSeqEvent()
        {
            Publisher.GetEvent<MachineOperation>().Subscribe(SequenceOperation, filter => filter.TargetSeqName == SeqName);
        }

        internal override void SequenceOperation(SequenceEvent sequence)
        {
            lock (m_SyncEvent)
            {
                if (sequence.TargetSeqName == SeqName)
                {
                    switch (sequence.MachineOpr)
                    {
                        case MachineOperationType.EndLotComp:
                            m_SeqFlag.EndLotComp = true;
                            break;
                        case MachineOperationType.ProcVisCont:
                            m_SeqFlag.ProcVisCont = true;
                            m_ContType = sequence.ContType;
                            break;
                        case MachineOperationType.ProcCodeReaderCont:
                            m_SeqFlag.ProcCodeReaderCont = true;
                            break;
                        case MachineOperationType.ProcVisFail:
                            m_SeqFlag.ProcVisFail = true;
                            m_FailType = sequence.FailType;
                            break;
                        case MachineOperationType.ProcCodeReaderFail:
                            m_SeqFlag.ProcCodeReaderFail = true;
                            m_FailType = sequence.FailType;
                            break;
                        case MachineOperationType.ProcContErrRtn:
                            m_SeqFlag.ProcContErrRtn = true;
                            break;
                        case MachineOperationType.ProcCont:
                            m_SeqNum = SN.Begin;
                            break;
                    }
                }
                base.SequenceOperation(sequence);
            }
        }

        public override void StartProduction()
        {
            if (Global.InitialStart)
            {
                Global.InitialStart = false;
                m_SeqNum = SN.Begin;
            }
        }

        public override void OperationChecking(bool checkopr)
        {
            if (checkopr)
            {
                checkOp = true;
            }
        }
        #endregion

        #region IO
        internal override void IOMapping()
        {
            #region Output
            AssignIO(OUT.DO0100_Buzzer);
            #endregion
        }
        #endregion
    }
}
