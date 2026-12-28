// ------------------------------------------------------------
// Copyright (c) Microsoft Corporation. All rights reserved.
// Licensed under the MIT License (MIT). See License.txt in the repo root for license information.
// ------------------------------------------------------------

namespace Microsoft.ServiceFabric.Powershell.Http
{
    using System;
    using System.Collections.Generic;
    using System.Management.Automation;
    using Microsoft.ServiceFabric.Common;

    /// <summary>
    /// Gets a list of repair tasks matching the given filters.
    /// </summary>
    [Cmdlet(VerbsCommon.Get, "SFRepairTaskList")]
    public partial class GetRepairTaskListCmdlet : CommonCmdletBase
    {
        /// <summary>
        /// Gets or sets TaskIdFilter. The repair task ID prefix to be matched.
        /// </summary>
        [Parameter(Mandatory = false, Position = 0)]
        public string TaskIdFilter { get; set; }

        /// <summary>
        /// Gets or sets StateFilter. A bitwise-OR of the following values, specifying which task states should be included in
        /// the result list.
        /// 
        /// - 1 - Created
        /// - 2 - Claimed
        /// - 4 - Preparing
        /// - 8 - Approved
        /// - 16 - Executing
        /// - 32 - Restoring
        /// - 64 - Completed
        /// </summary>
        [Parameter(Mandatory = false, Position = 1)]
        public int? StateFilter { get; set; }

        /// <summary>
        /// Gets or sets ExecutorFilter. The name of the repair executor whose claimed tasks should be included in the list.
        /// </summary>
        [Parameter(Mandatory = false, Position = 2)]
        public string ExecutorFilter { get; set; }

        /// <summary>
        /// Gets or sets ServiceId. The identity of the Repair Manager service. This is the full name of the service without
        /// the 'fabric:' URI scheme and with '~' in place of '/'.
        /// For example, System~RepairManagerService~public-a selects the External Repair Manager service
        /// fabric:/System/RepairManagerService/public-a.
        /// Omit this parameter to use the default Repair Manager. Use the same value for every operation on a repair task.
        /// This parameter requires api-version 12.1 or later.
        /// </summary>
        [Parameter(Mandatory = false, Position = 3)]
        public string ServiceId { get; set; }

        /// <inheritdoc/>
        protected override void ProcessRecordInternal()
        {
            var result = this.ServiceFabricClient.Repairs.GetRepairTaskListAsync(
                taskIdFilter: this.TaskIdFilter,
                stateFilter: this.StateFilter,
                executorFilter: this.ExecutorFilter,
                serviceId: this.ServiceId,
                cancellationToken: this.CancellationToken).GetAwaiter().GetResult();

            if (result != null)
            {
                foreach (var item in result)
                {
                    this.WriteObject(this.FormatOutput(item));
                }
            }
        }
    }
}
