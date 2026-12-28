// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

namespace Microsoft.ServiceFabric.Client.Http.Serialization
{
    using System;
    using System.Collections.Generic;
    using Microsoft.ServiceFabric.Common;
    using Newtonsoft.Json;
    using Newtonsoft.Json.Linq;

    /// <summary>
    /// Converter for <see cref="ExternalImpactLevel" />.
    /// </summary>
    internal class ExternalImpactLevelConverter
    {
        /// <summary>
        /// Gets the enum value by reading string value from reader.
        /// </summary>
        /// <param name="reader">The <see cref="T: Newtonsoft.Json.JsonReader" /> to read from, reader must be placed at first property.</param>
        /// <returns>The enum Value.</returns>
        public static ExternalImpactLevel? Deserialize(JsonReader reader)
        {
            var value = reader.ReadValueAsString();
            var obj = default(ExternalImpactLevel);

            if (string.Compare(value, "Invalid", StringComparison.OrdinalIgnoreCase) == 0)
            {
                obj = ExternalImpactLevel.Invalid;
            }
            else if (string.Compare(value, "None", StringComparison.OrdinalIgnoreCase) == 0)
            {
                obj = ExternalImpactLevel.None;
            }
            else if (string.Compare(value, "RestartNode", StringComparison.OrdinalIgnoreCase) == 0)
            {
                obj = ExternalImpactLevel.RestartNode;
            }
            else if (string.Compare(value, "RemoveNode", StringComparison.OrdinalIgnoreCase) == 0)
            {
                obj = ExternalImpactLevel.RemoveNode;
            }
            else if (string.Compare(value, "RemoveNodeData", StringComparison.OrdinalIgnoreCase) == 0)
            {
                obj = ExternalImpactLevel.RemoveNodeData;
            }
            else if (string.Compare(value, "FabricUpgrade", StringComparison.OrdinalIgnoreCase) == 0)
            {
                obj = ExternalImpactLevel.FabricUpgrade;
            }
            else if (string.Compare(value, "ApplicationUpgrade", StringComparison.OrdinalIgnoreCase) == 0)
            {
                obj = ExternalImpactLevel.ApplicationUpgrade;
            }
            else if (string.Compare(value, "Partition", StringComparison.OrdinalIgnoreCase) == 0)
            {
                obj = ExternalImpactLevel.Partition;
            }

            return obj;
        }

        /// <summary>
        /// Serializes the enum value.
        /// </summary>
        /// <param name="writer">The <see cref="T: Newtonsoft.Json.JsonWriter" /> to write to.</param>
        /// <param name="value">The object to serialize to JSON.</param>
        public static void Serialize(JsonWriter writer, ExternalImpactLevel? value)
        {
            switch (value)
            {
                case ExternalImpactLevel.Invalid:
                    writer.WriteStringValue("Invalid");
                    break;
                case ExternalImpactLevel.None:
                    writer.WriteStringValue("None");
                    break;
                case ExternalImpactLevel.RestartNode:
                    writer.WriteStringValue("RestartNode");
                    break;
                case ExternalImpactLevel.RemoveNode:
                    writer.WriteStringValue("RemoveNode");
                    break;
                case ExternalImpactLevel.RemoveNodeData:
                    writer.WriteStringValue("RemoveNodeData");
                    break;
                case ExternalImpactLevel.FabricUpgrade:
                    writer.WriteStringValue("FabricUpgrade");
                    break;
                case ExternalImpactLevel.ApplicationUpgrade:
                    writer.WriteStringValue("ApplicationUpgrade");
                    break;
                case ExternalImpactLevel.Partition:
                    writer.WriteStringValue("Partition");
                    break;
                default:
                    throw new ArgumentException($"Invalid value {value.ToString()} for enum type ExternalImpactLevel");
            }
        }
    }
}
