// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

namespace Microsoft.ServiceFabric.Common
{
    /// <summary>
    /// Defines values for ExternalImpactLevel.
    /// </summary>
    public enum ExternalImpactLevel
    {
        /// <summary>
        /// Invalid.
        /// </summary>
        Invalid,

        /// <summary>
        /// None.
        /// </summary>
        None,

        /// <summary>
        /// RestartNode.
        /// </summary>
        RestartNode,

        /// <summary>
        /// RemoveNode.
        /// </summary>
        RemoveNode,

        /// <summary>
        /// RemoveNodeData.
        /// </summary>
        RemoveNodeData,

        /// <summary>
        /// FabricUpgrade.
        /// </summary>
        FabricUpgrade,

        /// <summary>
        /// ApplicationUpgrade.
        /// </summary>
        ApplicationUpgrade,

        /// <summary>
        /// Partition.
        /// </summary>
        Partition,
    }
}
