using System;
using System.Runtime.InteropServices;

namespace LrcSyncEditor.Core
{
    /// <summary>
    /// 直接 P/Invoke 原生 onnxruntime.dll 的 C API，取代 Microsoft.ML.OnnxRuntime 受控封裝與其 System 相依。
    /// 參考 microsoft/onnxruntime (MIT) 的 onnxruntime_c_api.h 與官方 C# NativeMethods 的 OrtApi 函式指標表順序。
    /// </summary>
    public sealed class OrtSession : IDisposable
    {
        private readonly IntPtr _env;
        private readonly IntPtr _options;
        private readonly IntPtr _session;
        private readonly IntPtr _memoryInfo;
        private readonly IntPtr _inputName;
        private readonly IntPtr _outputName;
        private readonly IntPtr[] _inputNames;
        private readonly IntPtr[] _outputNames;
        private readonly IntPtr[] _inputValues = new IntPtr[1];
        private readonly IntPtr[] _outputValues = new IntPtr[1];
        private bool _disposed;

        public OrtSession(string modelPath, int intraOpThreads)
        {
            _inputName = Marshal.StringToHGlobalAnsi("input");
            _outputName = Marshal.StringToHGlobalAnsi("output");
            _inputNames = new[] { _inputName };
            _outputNames = new[] { _outputName };
            try
            {
                OrtNative.Check(OrtNative.CreateEnv(2, "LrcSyncEditor", out _env));
                OrtNative.Check(OrtNative.CreateSessionOptions(out _options));
                OrtNative.Check(OrtNative.SetIntraOpNumThreads(_options, intraOpThreads));
                // ORT_ENABLE_ALL = 99。
                OrtNative.Check(OrtNative.SetSessionGraphOptimizationLevel(_options, 99));
                OrtNative.Check(OrtNative.CreateSession(_env, modelPath, _options, out _session));
                // OrtArenaAllocator = 1，OrtMemTypeDefault = 0。
                OrtNative.Check(OrtNative.CreateCpuMemoryInfo(1, 0, out _memoryInfo));
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        /// <summary>以 [1, 4, dimF, dimT] float 輸入推理，輸出寫入 outputBuffer。</summary>
        public void Run(float[] inputBuffer, long dimF, long dimT, float[] outputBuffer)
        {
            long[] shape = new long[] { 1, 4, dimF, dimT };
            GCHandle pin = GCHandle.Alloc(inputBuffer, GCHandleType.Pinned);
            IntPtr inputValue = IntPtr.Zero;
            try
            {
                // ONNX_TENSOR_ELEMENT_DATA_TYPE_FLOAT = 1。
                OrtNative.Check(OrtNative.CreateTensorWithDataAsOrtValue(_memoryInfo, pin.AddrOfPinnedObject(), (UIntPtr)(inputBuffer.Length * sizeof(float)), shape, (UIntPtr)shape.Length, 1, out inputValue));
                _inputValues[0] = inputValue;
                _outputValues[0] = IntPtr.Zero;
                OrtNative.Check(OrtNative.Run(_session, IntPtr.Zero, _inputNames, _inputValues, (UIntPtr)1, _outputNames, (UIntPtr)1, _outputValues));
                OrtNative.Check(OrtNative.GetTensorMutableData(_outputValues[0], out IntPtr data));
                Marshal.Copy(data, outputBuffer, 0, outputBuffer.Length);
            }
            finally
            {
                if (_outputValues[0] != IntPtr.Zero) OrtNative.ReleaseValue(_outputValues[0]);
                _outputValues[0] = IntPtr.Zero;
                if (inputValue != IntPtr.Zero) OrtNative.ReleaseValue(inputValue);
                pin.Free();
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            if (_memoryInfo != IntPtr.Zero) OrtNative.ReleaseMemoryInfo(_memoryInfo);
            if (_session != IntPtr.Zero) OrtNative.ReleaseSession(_session);
            if (_options != IntPtr.Zero) OrtNative.ReleaseSessionOptions(_options);
            if (_env != IntPtr.Zero) OrtNative.ReleaseEnv(_env);
            Marshal.FreeHGlobal(_inputName);
            Marshal.FreeHGlobal(_outputName);
        }
    }

    internal static class OrtNative
    {
        [DllImport("onnxruntime.dll", CallingConvention = CallingConvention.StdCall)]
        private static extern IntPtr OrtGetApiBase();

        // OrtApiBase 只有 GetApi 與 GetVersionString 兩個函式指標，永不變更。
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        internal delegate IntPtr DGetApi(uint version);

        internal delegate IntPtr DCreateEnv(int logLevel, [MarshalAs(UnmanagedType.LPStr)] string logId, out IntPtr env);
        internal delegate IntPtr DCreateSessionOptions(out IntPtr options);
        internal delegate IntPtr DSetIntraOpNumThreads(IntPtr options, int threads);
        internal delegate IntPtr DSetSessionGraphOptimizationLevel(IntPtr options, int level);
        internal delegate IntPtr DCreateSession(IntPtr env, [MarshalAs(UnmanagedType.LPWStr)] string modelPath, IntPtr options, out IntPtr session);
        internal delegate IntPtr DCreateCpuMemoryInfo(int allocatorType, int memType, out IntPtr memoryInfo);
        internal delegate IntPtr DCreateTensorWithDataAsOrtValue(IntPtr memoryInfo, IntPtr data, UIntPtr dataLength, long[] shape, UIntPtr shapeLength, int elementType, out IntPtr value);
        internal delegate IntPtr DRun(IntPtr session, IntPtr runOptions, IntPtr[] inputNames, IntPtr[] inputValues, UIntPtr inputCount, IntPtr[] outputNames, UIntPtr outputCount, IntPtr[] outputValues);
        internal delegate IntPtr DGetTensorMutableData(IntPtr value, out IntPtr data);
        internal delegate IntPtr DGetErrorMessage(IntPtr status);
        internal delegate void DRelease(IntPtr input);

        // OrtApi 函式指標表，順序與 onnxruntime_c_api.h 一致，新成員只加在尾端，已發布順序永不變更。只宣告到 ReleaseSessionOptions 為止。
        [StructLayout(LayoutKind.Sequential)]
        private struct OrtApi
        {
            public IntPtr CreateStatus;
            public IntPtr GetErrorCode;
            public IntPtr GetErrorMessage;
            public IntPtr CreateEnv;
            public IntPtr CreateEnvWithCustomLogger;
            public IntPtr EnableTelemetryEvents;
            public IntPtr DisableTelemetryEvents;
            public IntPtr CreateSession;
            public IntPtr CreateSessionFromArray;
            public IntPtr Run;
            public IntPtr CreateSessionOptions;
            public IntPtr SetOptimizedModelFilePath;
            public IntPtr CloneSessionOptions;
            public IntPtr SetSessionExecutionMode;
            public IntPtr EnableProfiling;
            public IntPtr DisableProfiling;
            public IntPtr EnableMemPattern;
            public IntPtr DisableMemPattern;
            public IntPtr EnableCpuMemArena;
            public IntPtr DisableCpuMemArena;
            public IntPtr SetSessionLogId;
            public IntPtr SetSessionLogVerbosityLevel;
            public IntPtr SetSessionLogSeverityLevel;
            public IntPtr SetSessionGraphOptimizationLevel;
            public IntPtr SetIntraOpNumThreads;
            public IntPtr SetInterOpNumThreads;
            public IntPtr CreateCustomOpDomain;
            public IntPtr CustomOpDomain_Add;
            public IntPtr AddCustomOpDomain;
            public IntPtr RegisterCustomOpsLibrary;
            public IntPtr SessionGetInputCount;
            public IntPtr SessionGetOutputCount;
            public IntPtr SessionGetOverridableInitializerCount;
            public IntPtr SessionGetInputTypeInfo;
            public IntPtr SessionGetOutputTypeInfo;
            public IntPtr SessionGetOverridableInitializerTypeInfo;
            public IntPtr SessionGetInputName;
            public IntPtr SessionGetOutputName;
            public IntPtr SessionGetOverridableInitializerName;
            public IntPtr CreateRunOptions;
            public IntPtr RunOptionsSetRunLogVerbosityLevel;
            public IntPtr RunOptionsSetRunLogSeverityLevel;
            public IntPtr RunOptionsSetRunTag;
            public IntPtr RunOptionsGetRunLogVerbosityLevel;
            public IntPtr RunOptionsGetRunLogSeverityLevel;
            public IntPtr RunOptionsGetRunTag;
            public IntPtr RunOptionsSetTerminate;
            public IntPtr RunOptionsUnsetTerminate;
            public IntPtr CreateTensorAsOrtValue;
            public IntPtr CreateTensorWithDataAsOrtValue;
            public IntPtr IsTensor;
            public IntPtr GetTensorMutableData;
            public IntPtr FillStringTensor;
            public IntPtr GetStringTensorDataLength;
            public IntPtr GetStringTensorContent;
            public IntPtr CastTypeInfoToTensorInfo;
            public IntPtr GetOnnxTypeFromTypeInfo;
            public IntPtr CreateTensorTypeAndShapeInfo;
            public IntPtr SetTensorElementType;
            public IntPtr SetDimensions;
            public IntPtr GetTensorElementType;
            public IntPtr GetDimensionsCount;
            public IntPtr GetDimensions;
            public IntPtr GetSymbolicDimensions;
            public IntPtr GetTensorShapeElementCount;
            public IntPtr GetTensorTypeAndShape;
            public IntPtr GetTypeInfo;
            public IntPtr GetValueType;
            public IntPtr CreateMemoryInfo;
            public IntPtr CreateCpuMemoryInfo;
            public IntPtr CompareMemoryInfo;
            public IntPtr MemoryInfoGetName;
            public IntPtr MemoryInfoGetId;
            public IntPtr MemoryInfoGetMemType;
            public IntPtr MemoryInfoGetType;
            public IntPtr AllocatorAlloc;
            public IntPtr AllocatorFree;
            public IntPtr AllocatorGetInfo;
            public IntPtr GetAllocatorWithDefaultOptions;
            public IntPtr AddFreeDimensionOverride;
            public IntPtr GetValue;
            public IntPtr GetValueCount;
            public IntPtr CreateValue;
            public IntPtr CreateOpaqueValue;
            public IntPtr GetOpaqueValue;
            public IntPtr KernelInfoGetAttributeFloat;
            public IntPtr KernelInfoGetAttributeInt64;
            public IntPtr KernelInfoGetAttributeString;
            public IntPtr KernelContextGetInputCount;
            public IntPtr KernelContextGetOutputCount;
            public IntPtr KernelContextGetInput;
            public IntPtr KernelContextGetOutput;
            public IntPtr ReleaseEnv;
            public IntPtr ReleaseStatus;
            public IntPtr ReleaseMemoryInfo;
            public IntPtr ReleaseSession;
            public IntPtr ReleaseValue;
            public IntPtr ReleaseRunOptions;
            public IntPtr ReleaseTypeInfo;
            public IntPtr ReleaseTensorTypeAndShapeInfo;
            public IntPtr ReleaseSessionOptions;
        }

        private static readonly OrtApi Api = LoadApi();

        public static readonly DCreateEnv CreateEnv = Get<DCreateEnv>(Api.CreateEnv);
        public static readonly DCreateSessionOptions CreateSessionOptions = Get<DCreateSessionOptions>(Api.CreateSessionOptions);
        public static readonly DSetIntraOpNumThreads SetIntraOpNumThreads = Get<DSetIntraOpNumThreads>(Api.SetIntraOpNumThreads);
        public static readonly DSetSessionGraphOptimizationLevel SetSessionGraphOptimizationLevel = Get<DSetSessionGraphOptimizationLevel>(Api.SetSessionGraphOptimizationLevel);
        public static readonly DCreateSession CreateSession = Get<DCreateSession>(Api.CreateSession);
        public static readonly DCreateCpuMemoryInfo CreateCpuMemoryInfo = Get<DCreateCpuMemoryInfo>(Api.CreateCpuMemoryInfo);
        public static readonly DCreateTensorWithDataAsOrtValue CreateTensorWithDataAsOrtValue = Get<DCreateTensorWithDataAsOrtValue>(Api.CreateTensorWithDataAsOrtValue);
        public static readonly DRun Run = Get<DRun>(Api.Run);
        public static readonly DGetTensorMutableData GetTensorMutableData = Get<DGetTensorMutableData>(Api.GetTensorMutableData);
        public static readonly DRelease ReleaseEnv = Get<DRelease>(Api.ReleaseEnv);
        public static readonly DRelease ReleaseMemoryInfo = Get<DRelease>(Api.ReleaseMemoryInfo);
        public static readonly DRelease ReleaseSession = Get<DRelease>(Api.ReleaseSession);
        public static readonly DRelease ReleaseValue = Get<DRelease>(Api.ReleaseValue);
        public static readonly DRelease ReleaseSessionOptions = Get<DRelease>(Api.ReleaseSessionOptions);
        private static readonly DGetErrorMessage GetErrorMessage = Get<DGetErrorMessage>(Api.GetErrorMessage);
        private static readonly DRelease ReleaseStatus = Get<DRelease>(Api.ReleaseStatus);

        private static OrtApi LoadApi()
        {
            IntPtr apiBase = OrtGetApiBase();
            IntPtr getApiPointer = Marshal.ReadIntPtr(apiBase);
            DGetApi getApi = (DGetApi)Marshal.GetDelegateForFunctionPointer(getApiPointer, typeof(DGetApi));
            // 用到的成員全是 API 版本 1，請求 1 相容所有原生版本。
            IntPtr apiPointer = getApi(1);
            if (apiPointer == IntPtr.Zero) throw new InvalidOperationException(Strings.T("ErrorOnnxruntimeDllDoesSupportRequiredC"));
            return (OrtApi)Marshal.PtrToStructure(apiPointer, typeof(OrtApi));
        }

        private static T Get<T>(IntPtr pointer) where T : class
        {
            return (T)(object)Marshal.GetDelegateForFunctionPointer(pointer, typeof(T));
        }

        public static void Check(IntPtr status)
        {
            if (status == IntPtr.Zero) return;
            string message = Marshal.PtrToStringAnsi(GetErrorMessage(status));
            ReleaseStatus(status);
            throw new InvalidOperationException(Strings.Format("ErrorONNXRuntimeError0", message));
        }
    }
}
