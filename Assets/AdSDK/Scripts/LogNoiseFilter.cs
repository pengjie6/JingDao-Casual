// 日志噪音过滤器：
// 过滤已确认无害的引擎/SDK 内部噪音日志，避免刷屏。
// - "System is (not/already) interested in this transform"：Unity 2021.3.45f2c1 引擎内部 Transform 系统日志，无堆栈、无影响；
// - "DEBUG/..."：Stark(TTSDK) SDK 调试日志；
// - "TTSDKLog:..."：TTSDKLog 自身 Awake/Init 噪音。
// 只在托管层拦截，不改动 SDK DLL；正常日志/警告/错误/异常全部原样放行。
using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AdSDK
{
	public static class LogNoiseFilter
	{
		private static readonly string[] NoisePrefixes =
		{
			"DEBUG/",
			"TTSDKLog:",
		};

		private static readonly string[] NoiseContains =
		{
			"System is not interested in this transform",
			"System is already interested in this transform",
		};

		private static FilterHandler _handler;

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void Install()
		{
			if (_handler != null)
				return;
			_handler = new FilterHandler(Debug.unityLogger.logHandler);
			Debug.unityLogger.logHandler = _handler;
		}

		private static bool ShouldFilter(string message)
		{
			if (string.IsNullOrEmpty(message))
				return false;
			for (int i = 0; i < NoiseContains.Length; i++)
			{
				if (message.Contains(NoiseContains[i]))
					return true;
			}

			for (int i = 0; i < NoisePrefixes.Length; i++)
			{
				if (message.StartsWith(NoisePrefixes[i], StringComparison.Ordinal))
					return true;
			}

			return false;
		}

		private class FilterHandler : ILogHandler
		{
			private readonly ILogHandler _default;

			public FilterHandler(ILogHandler defaultHandler)
			{
				_default = defaultHandler;
			}

			public void LogFormat(LogType logType, Object context, string format, params object[] args)
			{
				try
				{
					string message;
					if (args != null && args.Length == 1)
						message = args[0] as string ?? (args[0] != null ? args[0].ToString() : null);
					else
						message = string.Format(format, args);

					if (ShouldFilter(message))
						return;
				}
				catch
				{
					// 过滤逻辑本身出错时不要影响日志输出
				}

				_default.LogFormat(logType, context, format, args);
			}

			public void LogException(Exception exception, Object context)
			{
				_default.LogException(exception, context);
			}
		}
	}
}
