// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

namespace Microsoft.ServiceFabric.Common
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// For internal use only. Describes the expected impact of a repair on an external operation.
    /// 
    /// This type supports the Service Fabric platform; it is not meant to be used directly from your code.
    /// </summary>
    public partial class ExternalRepairImpactDescription : RepairImpactDescriptionBase
    {
        /// <summary>
        /// Initializes a new instance of the ExternalRepairImpactDescription class.
        /// </summary>
        /// <param name="externalImpactInfo">The expected impact of the repair.</param>
        public ExternalRepairImpactDescription(
            ExternalImpact externalImpactInfo)
            : base(
                Common.RepairImpactKind.External)
        {
            externalImpactInfo.ThrowIfNull(nameof(externalImpactInfo));
            this.ExternalImpactInfo = externalImpactInfo;
        }

        /// <summary>
        /// Gets the expected impact of the repair.
        /// </summary>
        public ExternalImpact ExternalImpactInfo { get; }
    }
}
