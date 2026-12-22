using Archipelago.MultiClient.Net;
using Archipelago.MultiClient.Net.Enums;
using Archipelago.MultiClient.Net.Helpers;
using Archipelago.MultiClient.Net.MessageLog.Messages;
using Archipelago.MultiClient.Net.Models;
using Archipelago.MultiClient.Net.Packets;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using static SilksongRandomizer.SaveState;

namespace SilksongRandomizer
{
    public sealed partial class Archipelago
    {
        private static string GetMapLogicPayloadJson(
            LoginSuccessful login
        )
        {
            Dictionary<string, object> payload =
                new Dictionary<string, object>(
                    StringComparer.Ordinal
                );
            payload["scuttlebrace_logic"] = GetIntegerSlotData(login, "scuttlebrace_logic", 0, 4) > 0;
            string refillCost = GetRequiredStringSlotData(login, "tool_refill_cost");
            if (refillCost != "normal" && refillCost != "free" && refillCost != "free_only_for_enabled_skips")
                throw new FormatException("Unsupported tool refill cost setting.");
            payload["tool_refill_cost"] = refillCost;
            if (login.SlotData.ContainsKey("map_tricks"))
                payload["tricks"] = GetRequiredObjectSlotData(login, "map_tricks");
            JObject compressedPayload = login.SlotData.ContainsKey("logic_base")
                ? BundledMapLogic.Restore(
                    GetRequiredStringSlotData(login, "logic_base"),
                    GetRequiredObjectSlotData(login, "logic_overrides"),
                    GetIntegerSlotData(login, "scuttlebrace_logic", 0, 4) > 0,
                    GetRequiredStringSlotData(login, "entrance_randomization") == "coupled"
                        ? GetRequiredStringSlotData(login, "entrance_randomization_scope") : null,
                    login.SlotData.ContainsKey("entrance_pairs")
                        ? GetRequiredObjectSlotData(login, "entrance_pairs") : null)
                : GetCompressedLogicPayload(login);
            if (compressedPayload == null)
            {
                payload["requirements"] = GetRequiredObjectSlotData(
                    login,
                    "requirements"
                );
                payload["abstract_requirements"] = GetRequiredObjectSlotData(
                    login,
                    "abstract_requirements"
                );
                payload["logic_item_dependencies"] = GetRequiredObjectSlotData(
                    login,
                    "logic_item_dependencies"
                );
                payload["logic_events"] = GetOptionalArraySlotData(
                    login,
                    "logic_events"
                );
            }
            else
            {
                payload["requirements"] = GetRequiredLogicPayloadObject(
                    compressedPayload,
                    "requirements"
                );
                payload["abstract_requirements"] =
                    GetRequiredLogicPayloadObject(
                        compressedPayload,
                        "abstract_requirements"
                    );
                payload["logic_item_dependencies"] =
                    GetRequiredLogicPayloadObject(
                        compressedPayload,
                        "logic_item_dependencies"
                    );
                payload["logic_events"] = GetOptionalLogicPayloadArray(
                    compressedPayload,
                    "logic_events"
                );
            }

            return JsonConvert.SerializeObject(payload);
        }

        private static JObject GetCompressedLogicPayload(
            LoginSuccessful login
        )
        {
            if (login == null || login.SlotData == null)
            {
                throw new FormatException(
                    "The APWorld connection did not provide slot data."
                );
            }

            bool hasFormat = login.SlotData.TryGetValue(
                "logic_payload_format",
                out object formatValue
            );
            bool hasPayload = login.SlotData.TryGetValue(
                "logic_payload",
                out object payloadValue
            );
            if (!hasFormat && !hasPayload)
            {
                return null;
            }
            if (!hasFormat || !hasPayload)
            {
                throw new FormatException(
                    "APWorld logic payload data is incomplete."
                );
            }
            if (!(formatValue is string format) ||
                !string.Equals(
                    format,
                    LogicPayloadFormat,
                    StringComparison.Ordinal
                ))
            {
                throw new FormatException(
                    "APWorld logic payload format is not supported."
                );
            }
            if (!(payloadValue is string encodedPayload) ||
                string.IsNullOrWhiteSpace(encodedPayload))
            {
                throw new FormatException(
                    "APWorld logic payload data is invalid."
                );
            }

            byte[] compressed;
            try
            {
                compressed = Convert.FromBase64String(encodedPayload);
            }
            catch (Exception ex)
            {
                throw new FormatException(
                    "APWorld logic payload is not valid base64.",
                    ex
                );
            }

            try
            {
                using (MemoryStream input = new MemoryStream(compressed))
                using (GZipStream gzip = new GZipStream(
                    input,
                    CompressionMode.Decompress
                ))
                using (MemoryStream output = new MemoryStream())
                {
                    byte[] buffer = new byte[8192];
                    int read;
                    while ((read = gzip.Read(buffer, 0, buffer.Length)) > 0)
                    {
                        if (output.Length + read > MaximumLogicPayloadBytes)
                        {
                            throw new FormatException(
                                "APWorld logic payload is too large."
                            );
                        }

                        output.Write(buffer, 0, read);
                    }

                    return JObject.Parse(
                        Encoding.UTF8.GetString(output.ToArray())
                    );
                }
            }
            catch (FormatException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new FormatException(
                    "APWorld logic payload could not be read.",
                    ex
                );
            }
        }

        private static JObject GetRequiredLogicPayloadObject(
            JObject payload,
            string key
        )
        {
            JToken value = payload[key];
            if (!(value is JObject objectValue))
            {
                throw new FormatException(
                    "APWorld logic payload is missing required setting '" +
                    key + "'."
                );
            }

            return objectValue;
        }

        private static JArray GetOptionalArraySlotData(
            LoginSuccessful login,
            string key
        )
        {
            if (login?.SlotData == null ||
                !login.SlotData.TryGetValue(key, out object value) ||
                value == null)
            {
                return new JArray();
            }
            if (value is JArray arrayValue)
            {
                return arrayValue;
            }
            throw new FormatException(
                "APWorld setting '" + key + "' must be an array."
            );
        }

        private static JArray GetOptionalLogicPayloadArray(
            JObject payload,
            string key
        )
        {
            JToken value = payload?[key];
            if (value == null || value.Type == JTokenType.Null)
            {
                return new JArray();
            }
            if (value is JArray arrayValue)
            {
                return arrayValue;
            }
            throw new FormatException(
                "APWorld logic payload setting '" + key +
                "' must be an array."
            );
        }

        private static IReadOnlyDictionary<string, string>
            GetRandomizedItemMarkerLocations(LoginSuccessful login)
        {
            const string key = "randomized_item_marker_locations";
            Dictionary<string, string> result =
                new Dictionary<string, string>(
                    StringComparer.OrdinalIgnoreCase
                );
            JObject locations = GetRequiredObjectSlotData(login, key);

            foreach (JProperty property in locations.Properties())
            {
                if (property.Value.Type != JTokenType.String ||
                    string.IsNullOrWhiteSpace(property.Name) ||
                    string.IsNullOrWhiteSpace(
                        property.Value.Value<string>()))
                {
                    throw new FormatException(
                        "APWorld setting '" + key +
                        "' must map item names to location names."
                    );
                }

                result[ItemSet.GetCanonicalItemName(property.Name)] =
                    LocationSet.GetCanonicalLocationName(
                        property.Value.Value<string>()
                    );
            }

            return new ReadOnlyDictionary<string, string>(result);
        }
    }
}
