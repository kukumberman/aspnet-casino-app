using System.Reflection;
using System.Text.Json;

namespace Api.Utils
{
    public sealed class MessageDispatcher : IDisposable
    {
        private readonly List<object> _listeners = new();
        private readonly Dictionary<Type, MethodInfo[]> _methodsByType = new();
        private readonly Dictionary<string, Type> _messageIdToType = new();

        private readonly string _discriminator;

        private JsonSerializerOptions _options = new(JsonSerializerDefaults.Web);

        public MessageDispatcher(string discriminator)
        {
            _discriminator = discriminator;
        }

        public void Dispose()
        {
            _listeners.Clear();
            _methodsByType.Clear();
            _methodsByType.Clear();
        }

        public bool AddListener(object listener)
        {
            if (listener == null)
            {
                return false;
            }

            if (_listeners.Contains(listener))
            {
                return false;
            }

            _listeners.Add(listener);

            var listenerType = listener.GetType();

            if (_methodsByType.ContainsKey(listenerType))
            {
                return false;
            }

            var methodsWithAttribute = listenerType
                .GetMethods(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                .Where(m => m.GetCustomAttributes().OfType<MessageAttribute>().Any())
                .ToArray();

            var methods = new List<MethodInfo>();

            for (int i = 0; i < methodsWithAttribute.Length; i++)
            {
                var method = methodsWithAttribute[i];
                var parameters = method.GetParameters();

                var attribute = method.GetCustomAttribute<MessageAttribute>();

                if (_messageIdToType.TryGetValue(attribute.Id, out var existingType))
                {
                    //Debug.LogWarning(
                    //    $"Found method duplicate, '{listenerType.Name}.{method.Name}' will not be called"
                    //);

                    continue;
                }

                if (parameters.Length > 1)
                {
                    //Debug.LogWarning(
                    //    $"Skipping '{listenerType.Name}.{method.Name}', method should have 0 or 1 parameter"
                    //);

                    continue;
                }

                if (parameters.Length == 0)
                {
                    _messageIdToType.Add(attribute.Id, null);
                }
                else if (parameters.Length == 1)
                {
                    _messageIdToType.Add(attribute.Id, parameters[0].ParameterType);
                }

                methods.Add(method);
            }

            _methodsByType[listenerType] = methods.ToArray();

            return true;
        }

        public bool RemoveListener(object listener)
        {
            return _listeners.Remove(listener);
        }

        public async Task InvokeMessage(string id, object? data)
        {
            for (int i = 0; i < _listeners.Count; i++)
            {
                await InvokeMessageForListener(_listeners[i], id, data);
            }
        }

        public async Task TryHandleJsonMessage(string json)
        {
            try
            {
                await HandleJsonMessage(json);
            }
            catch (Exception)
            {
                //
            }
        }

        private async Task HandleJsonMessage(string json)
        {
            using var doc = JsonDocument.Parse(json);

            if (!doc.RootElement.TryGetProperty(_discriminator, out var discriminatorElement))
            {
                return;
            }

            var discriminatorValue = discriminatorElement.GetString();

            if (discriminatorValue == null)
            {
                return;
            }

            if (!_messageIdToType.TryGetValue(discriminatorValue, out var messageType))
            {
                await InvokeMessage(discriminatorValue, null);
                return;
            }

            var message = JsonSerializer.Deserialize(
                doc.RootElement.GetRawText(),
                messageType,
                _options
            );

            if (message != null)
            {
                await InvokeMessage(discriminatorValue, message);
            }
            else
            {
                await InvokeMessage(discriminatorValue, null);
            }
        }

        private async Task InvokeMessageForListener(object listener, string id, object? data)
        {
            var listenerType = listener.GetType();

            var methods = _methodsByType[listenerType];

            var paramsArray = new object[] { data };

            for (int j = 0; j < methods.Length; j++)
            {
                var method = methods[j];

                var attribute = method.GetCustomAttribute<MessageAttribute>();

                if (attribute.Id != id)
                {
                    continue;
                }

                if (!_messageIdToType.TryGetValue(id, out var messageType))
                {
                    // event handler is not registered
                    continue;
                }

                if (data != null && data.GetType() == messageType)
                {
                    var maybeTask = method.Invoke(listener, paramsArray);

                    if (maybeTask is Task task)
                    {
                        await task;
                    }
                }
                else if (data == null && messageType == null)
                {
                    var maybeTask = method.Invoke(listener, null);

                    if (maybeTask is Task task)
                    {
                        await task;
                    }
                }
                else
                {
                    // unknown signature (e.g registered with 0 params and tried to call with 1 or vice-versa)
                }
            }
        }
    }
}
