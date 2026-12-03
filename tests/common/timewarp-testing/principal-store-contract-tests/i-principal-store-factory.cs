#region Purpose
// Shared IPrincipalStore contract case group IPrincipalStoreFactory; inherited by the
// in-memory and EF concrete fixtures so every backend pins the same semantics.
#endregion

namespace PrincipalStoreContract_;

using TimeWarp.Identity;

public interface IPrincipalStoreFactory
{
  IPrincipalStore CreateStore();
}
