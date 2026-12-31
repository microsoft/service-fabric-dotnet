// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

namespace Microsoft.ServiceFabric.Common
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// For internal use only. Describes the expected impact of an external operation.
    /// 
    /// This type supports the Service Fabric platform; it is not meant to be used directly from your code.
    /// </summary>
    public partial class ExternalImpact
    {
        /// <summary>
        /// Initializes a new instance of the ExternalImpact class.
        /// </summary>
        /// <param name="impactLevel">The level of impact expected. Possible values include: 'Invalid', 'None', 'RestartNode',
        /// 'RemoveNode', 'RemoveNodeData', 'FabricUpgrade', 'ApplicationUpgrade', 'Partition'</param>
        public ExternalImpact(
            ExternalImpactLevel? impactLevel)
        {
            impactLevel.ThrowIfNull(nameof(impactLevel));
            this.ImpactLevel = impactLevel;
        }

        /// <summary>
        /// Gets the level of impact expected. Possible values include: 'Invalid', 'None', 'RestartNode', 'RemoveNode',
        /// 'RemoveNodeData', 'FabricUpgrade', 'ApplicationUpgrade', 'Partition'
        /// </summary>
        public ExternalImpactLevel? ImpactLevel { get; }
    }
}
