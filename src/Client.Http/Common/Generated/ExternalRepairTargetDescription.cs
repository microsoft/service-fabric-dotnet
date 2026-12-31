// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

namespace Microsoft.ServiceFabric.Common
{
    using System;
    using System.Collections.Generic;

    /// <summary>
    /// For internal use only. Describes an external operation targeted by a repair action.
    /// 
    /// This type supports the Service Fabric platform; it is not meant to be used directly from your code.
    /// </summary>
    public partial class ExternalRepairTargetDescription : RepairTargetDescriptionBase
    {
        /// <summary>
        /// Initializes a new instance of the ExternalRepairTargetDescription class.
        /// </summary>
        public ExternalRepairTargetDescription()
            : base(
                Common.RepairTargetKind.External)
        {
        }
    }
}
